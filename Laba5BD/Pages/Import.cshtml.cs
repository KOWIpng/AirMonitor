using System.Diagnostics;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using AirReports;

// Великі CSV (наприклад, measurement) — піднімаємо ліміти запиту до 1 ГБ
[RequestSizeLimit(1_073_741_824)]
[RequestFormLimits(MultipartBodyLengthLimit = 1_073_741_824)]
public class ImportModel : DbPageModel
{
    [BindProperty] public string? TableName { get; set; }
    [BindProperty] public string Delimiter { get; set; } = "comma";
    [BindProperty] public bool HasHeader { get; set; } = true;
    [BindProperty] public bool SkipDuplicates { get; set; } = true;
    [BindProperty] public IFormFile? Csv { get; set; }

    public bool CanWrite { get; private set; }
    public string? Error { get; private set; }
    public string? Result { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (RequireLogin() is { } r) return r;
        await CheckPrivilegeAsync();
        return Page();
    }

    // Шаблон CSV (заголовок + приклад рядка) для вибраної таблиці
    public IActionResult OnGetTemplate(string table)
    {
        if (RequireLogin() is { } r) return r;
        var spec = ImportSpecs.Find(table);
        if (spec is null) return NotFound();

        var text = spec.Header + "\n" + spec.Sample + "\n";
        return File(new UTF8Encoding(false).GetBytes(text), "text/csv", $"{spec.Table}_template.csv");
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (RequireLogin() is { } r) return r;
        await CheckPrivilegeAsync();

        var spec = ImportSpecs.Find(TableName);
        if (spec is null) { Error = "Оберіть таблицю."; return Page(); }
        if (Csv is null || Csv.Length == 0) { Error = "Оберіть непорожній CSV-файл."; return Page(); }

        // значення розділювача — лише з «білого списку»
        var delimiterSql = Delimiter switch
        {
            "semicolon" => "';'",
            "tab" => "E'\\t'",
            _ => "','"
        };

        var sw = Stopwatch.StartNew();
        try
        {
            await using var conn = new NpgsqlConnection(ConnString);
            await conn.OpenAsync();
            // уся операція — в одній транзакції: або завантажується все, або нічого
            await using var tx = await conn.BeginTransactionAsync();

            var columns = string.Join(", ", spec.Columns.Select(c => $"\"{c}\" text"));
            await using (var create = new NpgsqlCommand($"CREATE TEMP TABLE tmp_import ({columns}) ON COMMIT DROP", conn, tx))
                await create.ExecuteNonQueryAsync();

            // 1) CSV -> тимчасова таблиця (COPY ... FROM STDIN працює на боці клієнта,
            //    тому не потрібні права на читання файлів сервера)
            using (var stream = Csv.OpenReadStream())
            using (var reader = new StreamReader(stream, new UTF8Encoding(false), detectEncodingFromByteOrderMarks: true))
            {
                var copySql = $"COPY tmp_import FROM STDIN (FORMAT csv, HEADER {(HasHeader ? "true" : "false")}, DELIMITER {delimiterSql})";
                await using var writer = await conn.BeginTextImportAsync(copySql);
                var buffer = new char[81920];
                int n;
                while ((n = await reader.ReadAsync(buffer, 0, buffer.Length)) > 0)
                    await writer.WriteAsync(buffer, 0, n);
            }

            long total;
            await using (var count = new NpgsqlCommand("SELECT count(*) FROM tmp_import", conn, tx))
                total = Convert.ToInt64(await count.ExecuteScalarAsync());

            // 2) тимчасова таблиця -> цільова (з перетворенням типів)
            var insertSql =
                $"INSERT INTO public.{spec.Table} ({spec.Target}) SELECT {spec.Select} FROM tmp_import" +
                (SkipDuplicates ? " ON CONFLICT DO NOTHING" : "");

            long inserted;
            await using (var insert = new NpgsqlCommand(insertSql, conn, tx) { CommandTimeout = 1800 })
                inserted = await insert.ExecuteNonQueryAsync();

            await tx.CommitAsync();
            sw.Stop();

            Result = $"Таблиця «{spec.Table}»: у файлі {total} рядків, додано {inserted}" +
                     (total > inserted ? $", пропущено як дублікати {total - inserted}" : "") +
                     $". Час: {sw.Elapsed.TotalSeconds:0.0} с.";
        }
        catch (PostgresException ex)
        {
            Error = ex.SqlState switch
            {
                "42501" => $"Недостатньо прав: {ex.MessageText}. Увійдіть як admin_user або виконайте sql/04_grants.sql.",
                "23503" => $"Порушено зовнішній ключ (немає пов'язаного запису): {ex.Detail ?? ex.MessageText}. Спершу завантажте таблиці, на які посилається ця.",
                "23505" => $"Дублікат ключа: {ex.Detail ?? ex.MessageText}. Увімкніть «Пропускати дублікати».",
                _ => $"Помилка PostgreSQL ({ex.SqlState}): {ex.MessageText}" +
                     (string.IsNullOrEmpty(ex.Where) ? "" : $" — {ex.Where}")
            };
            Error += " Нічого не збережено (транзакцію скасовано).";
        }
        catch (Exception ex)
        {
            Error = $"Помилка імпорту: {ex.Message} Нічого не збережено.";
        }

        return Page();
    }

    private async Task CheckPrivilegeAsync()
    {
        try
        {
            var list = await Db.QueryAsync(ConnString!,
                "SELECT has_table_privilege(current_user, 'public.station', 'INSERT')",
                r => r.GetBoolean(0));
            CanWrite = list.Count > 0 && list[0];
        }
        catch (NpgsqlException)
        {
            CanWrite = false;
        }
    }
}
