using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.Mvc;
using AirReports;

public class PowerBiModel : DbPageModel
{
    private readonly IConfiguration _config;
    private readonly IWebHostEnvironment _env;

    public PowerBiModel(IConfiguration config, IWebHostEnvironment env)
    {
        _config = config;
        _env = env;
    }

    public List<PbiReport> Reports { get; private set; } = new();
    public string? Message { get; private set; }
    public bool IsError { get; private set; }

    private void Load()
    {
        Reports = (_config.GetSection("PowerBI:Reports").Get<List<PbiReport>>() ?? new())
            .Where(r => !string.IsNullOrWhiteSpace(r.EmbedUrl) || !string.IsNullOrWhiteSpace(r.FilePath))
            .ToList();
    }

    // Шлях береться ЛИШЕ з конфігурації за індексом — користувач не може підставити довільний файл
    private string? ResolvePath(int index)
    {
        var report = Reports.ElementAtOrDefault(index);
        if (report is null || string.IsNullOrWhiteSpace(report.FilePath)) return null;

        var p = report.FilePath.Trim();
        return Path.IsPathRooted(p) ? p : Path.Combine(_env.ContentRootPath, p);
    }

    public IActionResult OnGet()
    {
        if (RequireLogin() is { } r) return r;
        Load();
        return Page();
    }

    // Відкрити .pbix у Power BI Desktop на цьому ж комп'ютері
    public IActionResult OnPostOpen(int index)
    {
        if (RequireLogin() is { } r) return r;
        Load();

        var path = ResolvePath(index);
        var ip = HttpContext.Connection.RemoteIpAddress;

        if (path is null)
            return Fail("Для цього звіту не задано шлях до файлу .pbix.");
        if (!OperatingSystem.IsWindows())
            return Fail("Автоматичне відкриття працює лише на Windows. Скористайтеся кнопкою «Завантажити .pbix».");
        if (ip is not null && !IPAddress.IsLoopback(ip))
            return Fail("Відкрити файл можна лише з комп'ютера, на якому запущено застосунок. Скористайтеся кнопкою «Завантажити .pbix».");
        if (!System.IO.File.Exists(path))
            return Fail($"Файл не знайдено: {path}");

        try
        {
            // UseShellExecute → Windows відкриє файл у програмі, асоційованій з .pbix (Power BI Desktop)
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            Message = "Запускаю Power BI Desktop… якщо вікно не з'явилося за кілька секунд — відкрийте файл вручну.";
            IsError = false;
        }
        catch (Exception ex)
        {
            return Fail($"Не вдалося відкрити файл: {ex.Message}");
        }

        return Page();
    }

    // Завантажити .pbix як файл
    public IActionResult OnGetDownload(int index)
    {
        if (RequireLogin() is { } r) return r;
        Load();

        var path = ResolvePath(index);
        if (path is null || !System.IO.File.Exists(path))
            return Fail("Файл .pbix не знайдено. Перевірте шлях у appsettings.json.");

        return PhysicalFile(path, "application/octet-stream", Path.GetFileName(path));
    }

    private IActionResult Fail(string message)
    {
        Message = message;
        IsError = true;
        return Page();
    }
}
