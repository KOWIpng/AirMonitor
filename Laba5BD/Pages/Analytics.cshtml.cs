using AirReports;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Npgsql;

public class AnalyticsModel : DbPageModel
{
    // 1 = PM2.5/PM10 по областях, 2 = PM2.5 шкідливий рівень, 3 = SO2, 4 = CO
    [BindProperty(SupportsGet = true)] public int Tab { get; set; } = 1;
    [BindProperty(SupportsGet = true)] public string? StationId { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? To { get; set; }

    public List<StationInfo> Stations { get; private set; } = new();
    public StationInfo? Station { get; private set; }
    public List<OblastMax> OblastRows { get; private set; } = new();
    public List<CategoryCount> CategoryRows { get; private set; } = new();
    public List<ChartDto> Charts { get; private set; } = new();
    public string? Error { get; private set; }

    public string TabTitle => Tab switch
    {
        2 => "PM2.5: шкідливий рівень",
        3 => "Діоксид сірки (SO₂)",
        4 => "Чадний газ (CO)",
        _ => "PM2.5 / PM10 за областями"
    };

    public async Task<IActionResult> OnGetAsync()
    {
        if (RequireLogin() is { } redirect) return redirect;
        if (Tab < 1 || Tab > 4) Tab = 1;

        var cs = ConnString!;
        try
        {
            Stations = await ReportQueries.StationsAsync(cs);

            if (Tab == 1)
                await LoadOblastsAsync(cs);
            else if (!string.IsNullOrWhiteSpace(StationId))
                await LoadCategoriesAsync(cs);
        }
        catch (NpgsqlException ex)
        {
            Error = ex.Message;
        }

        return Page();
    }

    private async Task LoadOblastsAsync(string cs)
    {
        var range = await ReportQueries.DataRangeAsync(cs);
        From ??= range.Min?.Date ?? new DateTime(2019, 1, 1);
        To ??= range.Max?.Date ?? DateTime.Today;

        if (From > To)
        {
            Error = "Дата «Від» має бути не пізніше дати «До».";
            return;
        }

        OblastRows = await ReportQueries.OblastMaxAsync(cs, From.Value, To.Value);

        var labels = OblastRows.Select(r => r.Oblast).ToArray();
        var period = $"в період з {From:dd-MM-yyyy} до {To:dd-MM-yyyy}";

        Charts.Add(new ChartDto(
            $"Максимальні значення, що були зафіксовані для твердих частинок PM2.5 по кожній області {period}",
            labels,
            new[] { new ChartSeries("Максимальне значення", OblastRows.Select(r => r.Pm25).ToArray(), "#15803d") }));

        Charts.Add(new ChartDto(
            $"Максимальні значення, що були зафіксовані для твердих частинок PM10 по кожній області {period}",
            labels,
            new[] { new ChartSeries("Максимальне значення", OblastRows.Select(r => r.Pm10).ToArray(), "#b45309") }));
    }

    private async Task LoadCategoriesAsync(string cs)
    {
        Station = Stations.FirstOrDefault(s => s.Id == StationId);

        var (codes, harmfulOnly, color, title) = Tab switch
        {
            2 => (ReportConfig.Pm25Codes, true, "#38bdf8",
                  "Кількість середньодобових значень твердих частинок PM2.5, що відносяться до шкідливого рівня на станції"),
            3 => (ReportConfig.So2Codes, false, "#ff6b6b",
                  "Категорії оптимальних значень та кількість вимірювань середньодобових значень діоксиду сірки (SO2), що відповідають категоріям"),
            _ => (ReportConfig.CoCodes, false, "#8e2de2",
                  "Категорії оптимальних значень та кількість вимірювань середньодобових значень чадного газу (CO), що відповідають категоріям")
        };

        var rows = await ReportQueries.CategoryCountsAsync(cs, StationId!, codes);

        if (harmfulOnly)
        {
            rows = rows
                .Where(r => ReportConfig.HarmfulCategories.Contains(r.Category, StringComparer.OrdinalIgnoreCase))
                .ToList();
        }

        CategoryRows = rows;

        Charts.Add(new ChartDto(
            title,
            rows.Select(r => r.Category).ToArray(),
            new[] { new ChartSeries("Кількість середньодобових значень", rows.Select(r => (decimal?)r.Count).ToArray(), color) },
            ColorByCategory: false, // true — розфарбувати стовпчики кольорами шкали AQI замість одного кольору
            XTitle: "Категорія шкідливих рівнів"));
    }
}
