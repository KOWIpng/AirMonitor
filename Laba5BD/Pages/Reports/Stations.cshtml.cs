using System.Text;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using AirReports;

public class StationsReportModel : DbPageModel
{
    [BindProperty(SupportsGet = true)] public string Status { get; set; } = "";

    public List<ConnectedStation> Rows { get; private set; } = new();
    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (RequireLogin() is { } r) return r;
        await LoadAsync();
        return Page();
    }

    // /Reports/Stations?handler=Pdf
    public async Task<IActionResult> OnGetPdfAsync()
    {
        if (RequireLogin() is { } r) return r;
        await LoadAsync();
        if (Error != null) return Page();

        var bytes = PdfReports.ConnectedStations(Rows, Status);
        return File(bytes, "application/pdf", $"connected_stations_{DateTime.Now:yyyyMMdd_HHmm}.pdf");
    }

    // /Reports/Stations?handler=Csv
    public async Task<IActionResult> OnGetCsvAsync()
    {
        if (RequireLogin() is { } r) return r;
        await LoadAsync();
        if (Error != null) return Page();

        var sb = new StringBuilder();
        sb.AppendLine("Номер;Місто;Адреса;Статус;Джерело;Підключена з;Параметри");
        foreach (var s in Rows)
        {
            sb.AppendLine(string.Join(';',
                Fmt.Csv(s.Number), Fmt.Csv(s.City), Fmt.Csv(s.Address), Fmt.Csv(s.Status), Fmt.Csv(s.Source),
                Fmt.Csv(Fmt.Date(s.ConnectedAt)), Fmt.Csv(string.Join(", ", s.Params))));
        }

        var bom = new UTF8Encoding(true).GetPreamble(); // BOM, щоб Excel правильно показав кирилицю
        var body = Encoding.UTF8.GetBytes(sb.ToString());
        return File(bom.Concat(body).ToArray(), "text/csv", $"connected_stations_{DateTime.Now:yyyyMMdd_HHmm}.csv");
    }

    private async Task LoadAsync()
    {
        try
        {
            Rows = await ReportQueries.ConnectedStationsAsync(ConnString!, Status ?? "");
        }
        catch (NpgsqlException ex)
        {
            Error = ex.Message;
        }
    }
}
