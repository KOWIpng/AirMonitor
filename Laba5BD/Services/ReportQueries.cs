using Npgsql;
using NpgsqlTypes;

namespace AirReports;

/// <summary>Усі SQL-запити звітів. Працюють під будь-яким користувачем з правом SELECT.</summary>
public static class ReportQueries
{
    static NpgsqlParameter P(string name, object? value) => new(name, value ?? DBNull.Value);
    static NpgsqlParameter D(string name, DateTime value) => new(name, NpgsqlDbType.Date) { Value = value.Date };



    public static Task<List<StationInfo>> StationsAsync(string cs) => Db.QueryAsync(cs, @"
SELECT TRIM(s.id_station), COALESCE(s.number, ''), COALESCE(s.city, ''), COALESCE(a.address, '')
FROM station s
LEFT JOIN LATERAL (
    SELECT sa.address FROM station_address sa WHERE sa.id_station = s.id_station LIMIT 1
) a ON TRUE
ORDER BY s.city, s.number",
        r => new StationInfo(r.Str(0), r.Str(1), r.Str(2), r.Str(3)));

    /// <summary>Перша та остання дата вимірювань (для значень за замовчуванням у формах).</summary>
    public static async Task<(DateTime? Min, DateTime? Max)> DataRangeAsync(string cs)
    {
        var list = await Db.QueryAsync(cs,
            "SELECT MIN(created_at), MAX(created_at) FROM measurement",
            r => (r.Dt(0), r.Dt(1)));
        return list.Count > 0 ? list[0] : (null, null);
    }

    // ---------- : список підключених станцій ----------

    public static Task<List<ConnectedStation>> ConnectedStationsAsync(string cs, string status) => Db.QueryAsync(cs, @"
SELECT TRIM(s.id_station),
       COALESCE(s.number, ''),
       COALESCE(s.city, ''),
       COALESCE(a.address, ''),
       COALESCE(s.status::text, ''),
       COALESCE(s.source_type::text, ''),
       f.first_at,
       p.params
FROM station s
LEFT JOIN LATERAL (
    SELECT sa.address FROM station_address sa WHERE sa.id_station = s.id_station LIMIT 1
) a ON TRUE
LEFT JOIN LATERAL (
    SELECT MIN(m.created_at) AS first_at FROM measurement m WHERE m.id_station = s.id_station
) f ON TRUE
LEFT JOIN LATERAL (
    SELECT ARRAY(
        SELECT mu.name || CASE WHEN COALESCE(mu.unit, '') <> '' THEN ' (' || mu.unit || ')' ELSE '' END
        FROM station_measured_unit smu
        JOIN measured_unit mu ON mu.id_measured_unit = smu.id_measured_unit
        WHERE smu.id_station = s.id_station
        ORDER BY mu.name
    ) AS params
) p ON TRUE
WHERE (@status = '' OR s.status::text = @status)
ORDER BY s.city, s.number",
        r => new ConnectedStation(
            r.Str(0), r.Str(1), r.Str(2), r.Str(3), r.Str(4), r.Str(5),
            r.Dt(6),
            r.IsDBNull(7) ? Array.Empty<string>() : r.GetFieldValue<string[]>(7)),
        P("status", status ?? ""));

    // ---------- : результати вимірювань станції за період ----------

    public static Task<List<MeasurementStat>> MeasurementStatsAsync(string cs, string stationId, DateTime from, DateTime to) =>
        Db.QueryAsync(cs, @"
SELECT mu.name,
       COALESCE(mu.unit, ''),
       MAX(m.value),
       MIN(m.value),
       ROUND(AVG(m.value), 2),
       COUNT(*)
FROM measurement m
JOIN measured_unit mu ON mu.id_measured_unit = m.id_measured_unit
WHERE m.id_station = @st::bpchar
  AND m.created_at >= @d1
  AND m.created_at <  (@d2 + 1)
GROUP BY mu.id_measured_unit, mu.name, mu.unit
ORDER BY mu.name",
            r => new MeasurementStat(r.Str(0), r.Str(1), r.Dec(2), r.Dec(3), r.Dec(4), r.GetInt64(5)),
            P("st", stationId), D("d1", from), D("d2", to));

    // ---------- ЛР7, завдання 1: максимуми PM2.5 / PM10 по областях ----------

    // Область визначається за містом станції (див. ReportConfig.RegionMapSql);
    // якщо міста немає в довіднику — показується саме місто.
    public static Task<List<OblastMax>> OblastMaxAsync(string cs, DateTime from, DateTime to) => Db.QueryAsync(cs, $@"
SELECT COALESCE(reg.oblast, s.city) AS oblast,
       MAX(m.value) FILTER (WHERE lower(mu.code) = ANY(@pm25)),
       MAX(m.value) FILTER (WHERE lower(mu.code) = ANY(@pm10))
FROM measurement m
JOIN measured_unit mu ON mu.id_measured_unit = m.id_measured_unit
JOIN station s ON s.id_station = m.id_station
LEFT JOIN {ReportConfig.RegionMapSql} ON reg.city = s.city
WHERE m.created_at >= @d1
  AND m.created_at <  (@d2 + 1)
  AND (lower(mu.code) = ANY(@pm25) OR lower(mu.code) = ANY(@pm10))
  AND COALESCE(reg.oblast, s.city) IS NOT NULL
GROUP BY 1
ORDER BY 1",
        r => new OblastMax(r.Str(0), r.Dec(1), r.Dec(2)),
        P("pm25", ReportConfig.Pm25Codes), P("pm10", ReportConfig.Pm10Codes), D("d1", from), D("d2", to));

    // ---------- : кількість середньодобових значень по категоріях ----------

    /// <summary>
    /// 1) рахуємо середньодобове значення показника на станції;
    /// 2) для кожної доби знаходимо категорію: найвищий поріг bottom ≤ середнього;
    /// 3) групуємо за категорією (порядок — як оголошено в enum category_type).
    /// </summary>
    public static Task<List<CategoryCount>> CategoryCountsAsync(string cs, string stationId, string[] codes) =>
        Db.QueryAsync(cs, @"
WITH daily AS (
    SELECT mu.id_measured_unit AS id_mu,
           m.created_at::date  AS d,
           AVG(m.value)        AS avg_value
    FROM measurement m
    JOIN measured_unit mu ON mu.id_measured_unit = m.id_measured_unit
    WHERE m.id_station = @st::bpchar
      AND lower(mu.code) = ANY(@codes)
    GROUP BY mu.id_measured_unit, m.created_at::date
)
SELECT c.category::text, COUNT(*)
FROM daily
JOIN LATERAL (
    SELECT bp.category
    FROM breakpoint bp
    WHERE bp.id_measured_unit = daily.id_mu
      AND bp.time_period::text = ANY(@periods)
      AND (@calc = '' OR bp.calculation_type::text = @calc)
      AND COALESCE(bp.bottom, 0) <= daily.avg_value
    ORDER BY COALESCE(bp.bottom, 0) DESC
    LIMIT 1
) c ON TRUE
GROUP BY c.category
ORDER BY c.category",
            r => new CategoryCount(r.Str(0), r.GetInt64(1)),
            P("st", stationId), P("codes", codes),
            P("periods", ReportConfig.DailyPeriods), P("calc", ReportConfig.DailyCalculation));
}
