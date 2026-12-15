namespace AirReports;

public record StationInfo(string Id, string Number, string City, string Address)
{
    public string Label =>
        $"№ {Number} — {City}" + (string.IsNullOrWhiteSpace(Address) ? "" : $", {Address}");
}

public record ConnectedStation(
    string Id, string Number, string City, string Address,
    string Status, string Source, DateTime? ConnectedAt, string[] Params);

public record MeasurementStat(string Name, string Unit, decimal? Max, decimal? Min, decimal? Avg, long Count);

public record OblastMax(string Oblast, decimal? Pm25, decimal? Pm10);

public record CategoryCount(string Category, long Count);

public record ChartSeries(string Label, decimal?[] Data, string Color);

public record ChartDto(string Title, string[] Labels, ChartSeries[] Series, bool ColorByCategory = false, string XTitle = "");

/// <summary>Звіт Power BI для вбудовування (секція PowerBI:Reports в appsettings.json).</summary>
public class PbiReport
{
    public string Title { get; set; } = "Станції та вимірювання";
    public string Description { get; set; } = "Список станцій + результати за період";
    public string EmbedUrl { get; set; } = "";   // посилання для вбудовування (після публікації)
    public string FilePath { get; set; } = "C:/Users/sophi/OneDrive/Документи/AirReports.pbix";   // шлях до локального .pbix (відкривається в Power BI Desktop)
}
