using System.Text;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using AirReports;

public class MeasurementsReportModel : DbPageModel
{
    [BindProperty(SupportsGet = true)] public string? StationId { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? To { get; set; }

    public List<StationInfo> Stations { get; private set; } = new();
    public StationInfo? Station { get; private set; }
    public List<MeasurementStat> Rows { get; private set; } = new();
    public string? Error { get; private set; }
    public bool HasResult { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (RequireLogin() is { } r) return r;
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnGetPdfAsync()
    {
        if (RequireLogin() is { } r) return r;
        await LoadAsync();
        if (!HasResult) return Page();

        var bytes = PdfReports.Measurements(Station, StationId!, From!.Value, To!.Value, Rows);
        return File(bytes, "application/pdf", $"measurements_{StationId}_{From:yyyyMMdd}_{To:yyyyMMdd}.pdf");
    }

    public async Task<IActionResult> OnGetCsvAsync()
    {
        if (RequireLogin() is { } r) return r;
        await LoadAsync();
        if (!HasResult) return Page();

        var sb = new StringBuilder();
        sb.AppendLine("Параметр;Одиниця;Максимум;Мінімум;Середнє;Кількість вимірювань");
        foreach (var m in Rows)
        {
            sb.AppendLine(string.Join(';',
                Fmt.Csv(m.Name), Fmt.Csv(m.Unit), Fmt.NumCsv(m.Max), Fmt.NumCsv(m.Min), Fmt.NumCsv(m.Avg), m.Count));
        }

        var bom = new UTF8Encoding(true).GetPreamble();
        var body = Encoding.UTF8.GetBytes(sb.ToString());
        return File(bom.Concat(body).ToArray(), "text/csv", $"measurements_{StationId}_{From:yyyyMMdd}_{To:yyyyMMdd}.csv");
    }

    private async Task LoadAsync()
    {
        var cs = ConnString!;
        try
        {
            Stations = await ReportQueries.StationsAsync(cs);

            // значення за замовчуванням — увесь діапазон дат, що є в базі
            var range = await ReportQueries.DataRangeAsync(cs);
            From ??= range.Min?.Date ?? DateTime.Today.AddMonths(-1);
            To ??= range.Max?.Date ?? DateTime.Today;

            if (string.IsNullOrWhiteSpace(StationId)) return;

            if (From > To)
            {
                Error = "Дата «Від» має бути не пізніше дати «До».";
                return;
            }

            Station = Stations.FirstOrDefault(s => s.Id == StationId);
            Rows = await ReportQueries.MeasurementStatsAsync(cs, StationId, From.Value, To.Value);
            HasResult = true;
        }
        catch (NpgsqlException ex)
        {
            Error = ex.Message;
        }
    }
}
