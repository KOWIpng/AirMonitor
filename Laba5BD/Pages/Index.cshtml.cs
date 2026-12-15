using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Npgsql;

public class IndexModel : PageModel
{
    public void OnGet() { }

    public IActionResult OnPost(string username, string password)
    {
        // NpgsqlConnectionStringBuilder екранує спецсимволи (; = тощо) у логіні/паролі
        var csb = new NpgsqlConnectionStringBuilder
        {
            Host = "localhost",
            Database = "AirMesure_clone",
            Username = username,
            Password = password,
            Timeout = 10
        };

        try
        {
            // PostgreSQL сам перевіряє, чи існує користувач і чи правильний пароль
            using var conn = new NpgsqlConnection(csb.ConnectionString);
            conn.Open();

            // чи має користувач право додавати дані (показує пункт меню «Імпорт»;
            // реальні права все одно перевіряє PostgreSQL)
            using var cmd = new NpgsqlCommand(
                "SELECT has_table_privilege(current_user, 'public.station', 'INSERT')", conn);
            var canWrite = cmd.ExecuteScalar() is true;

            HttpContext.Session.SetString("DbConnection", csb.ConnectionString);
            HttpContext.Session.SetString("CurrentUser", username);
            HttpContext.Session.SetString("CanWrite", canWrite ? "1" : "0");

            return RedirectToPage("/DataView");
        }
        catch (Exception)
        {
            ModelState.AddModelError(string.Empty, "Помилка доступу: невірний логін або пароль, або база недоступна.");
            return Page();
        }
    }
}