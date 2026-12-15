using System.Data;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using AirReports;

public class DataViewModel : DbPageModel
{
    
    public static readonly (string Name, string Title)[] Tables =
    {
        ("station", "Станції"),
        ("station_address", "Адреси станцій"),
        ("measured_unit", "Одиниці виміру / параметри"),
        ("station_measured_unit", "Параметри станцій"),
        ("measurement", "Вимірювання"),
        ("breakpoint", "Пороги категорій (BreakPoint)"),
        ("kmda_station", "Станції КМДА"),
        ("saveecobot_station", "Станції SaveEcoBot"),
        ("mqtt_server", "MQTT-сервери"),
        ("mqtt_server_message_unit", "MQTT-повідомлення"),
        ("favorite_station", "Обрані станції")
    };

    public static readonly int[] Limits = { 50, 100, 500, 1000 };

    [BindProperty] public string? TableName { get; set; }
    [BindProperty] public int Limit { get; set; } = 100;

    public DataTable? Data { get; private set; }

    public IActionResult OnGet() => RequireLogin() ?? Page();

    public IActionResult OnPost()
    {
        if (RequireLogin() is { } redirect) return redirect;

        if (!Tables.Any(t => t.Name == TableName))
        {
            ModelState.AddModelError(string.Empty, "Невідома таблиця.");
            return Page();
        }
        if (!Limits.Contains(Limit)) Limit = 100;

        try
        {
            using var conn = new NpgsqlConnection(ConnString);
            conn.Open();
            using var cmd = new NpgsqlCommand($"SELECT * FROM public.{TableName} LIMIT {Limit}", conn);
            using var reader = cmd.ExecuteReader();

            Data = new DataTable();
            Data.Load(reader);
        }
        catch (PostgresException ex)
        {
            
            ModelState.AddModelError(string.Empty, ex.SqlState == "42501"
                ? $"Помилка PostgreSQL: {ex.MessageText}. У цього користувача немає прав на таблицю (адміністратору виконайте sql/04_grants.sql)."
                : $"Помилка PostgreSQL: {ex.MessageText}");
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, $"Помилка: {ex.Message}");
        }

        return Page();
    }
}
