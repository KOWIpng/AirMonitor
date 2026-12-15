using System.Globalization;
using Npgsql;

namespace AirReports;

/// <summary>Мінімальна обгортка над Npgsql: виконує SQL і мапить рядки у типізовані об'єкти.</summary>
public static class Db
{
    public static async Task<List<T>> QueryAsync<T>(
        string connString,
        string sql,
        Func<NpgsqlDataReader, T> map,
        params NpgsqlParameter[] ps)
    {
        await using var conn = new NpgsqlConnection(connString);
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.CommandTimeout = 120; // звіти по великій таблиці measurement можуть рахуватись довго
        cmd.Parameters.AddRange(ps);

        await using var reader = await cmd.ExecuteReaderAsync();
        var list = new List<T>();
        while (await reader.ReadAsync())
            list.Add(map(reader));
        return list;
    }
}

public static class ReaderExt
{
    public static string Str(this NpgsqlDataReader r, int i) => r.IsDBNull(i) ? "" : r.GetString(i).Trim();
    public static decimal? Dec(this NpgsqlDataReader r, int i) => r.IsDBNull(i) ? null : r.GetDecimal(i);
    public static DateTime? Dt(this NpgsqlDataReader r, int i) => r.IsDBNull(i) ? null : r.GetDateTime(i);
}

public static class Fmt
{
    public static string Num(decimal? v) =>
        v is null ? "—" : v.Value.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>Число для CSV (десяткова кома — для українського Excel).</summary>
    public static string NumCsv(decimal? v) => Num(v).Replace('.', ',');

    public static string Date(DateTime? d) => d is null ? "—" : d.Value.ToLocalTime().ToString("dd.MM.yyyy");

    public static string Csv(string? s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
}
