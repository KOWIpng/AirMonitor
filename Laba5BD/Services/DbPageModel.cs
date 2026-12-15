using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AirReports;

/// <summary>Базовий клас сторінок, що потребують входу (рядок підключення береться із сесії).</summary>
public abstract class DbPageModel : PageModel
{
    protected string? ConnString => HttpContext.Session.GetString("DbConnection");

    public string CurrentUser => HttpContext.Session.GetString("CurrentUser") ?? "";

    protected IActionResult? RequireLogin() => ConnString is null ? RedirectToPage("/Index") : null;
}
