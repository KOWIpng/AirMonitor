namespace AirReports;

/// <summary>
/// Опис CSV-імпорту однієї таблиці (повторює ваші COPY-скрипти).
/// Файл завантажується у тимчасову таблицю tmp_import (усі колонки text),
/// потім INSERT ... SELECT перетворює типи (enum, point, timestamptz, numeric).
/// </summary>
public record ImportSpec(
    string Table,
    string Title,
    string[] Columns,      // порядок колонок у CSV
    string Target,         // колонки цільової таблиці
    string Select,         // вирази для INSERT ... SELECT (посилаються на колонки CSV)
    string Hint,
    string Sample)
{
    public string Header => string.Join(",", Columns);
}

public static class ImportSpecs
{
    // Порядок — за залежностями зовнішніх ключів (завантажуйте зверху вниз)
    public static readonly ImportSpec[] All =
    {
        new("station", "Станції",
            new[] { "id_station", "city", "number", "source_type", "status" },
            "id_station, city, number, source_type, status",
            @"id_station, city, number,
              CASE source_type WHEN '0' THEN 'SaveEcoBot'::source_type
                               WHEN '1' THEN 'KMDA'::source_type
                               WHEN '2' THEN 'MQTT server'::source_type
                               ELSE source_type::source_type END,
              CASE status WHEN '0' THEN 'Active'::status_type
                          WHEN '1' THEN 'Inactive'::status_type
                          ELSE status::status_type END",
            "source_type: 0 = SaveEcoBot, 1 = KMDA, 2 = MQTT server (або сама назва); status: 0 = Active, 1 = Inactive (або назва).",
            "1,Kyiv,42,1,0"),

        new("measured_unit", "Показники (одиниці виміру)",
            new[] { "id_measured_unit", "code", "name", "unit", "description" },
            "id_measured_unit, code, name, unit, description",
            "id_measured_unit, code, name, unit, description",
            "Прості текстові поля.",
            "6,pm2.5,PM2.5,mkg/m3,Дрібні частинки"),

        new("station_address", "Адреси станцій",
            new[] { "id_station_address", "address", "lon", "lat", "id_station" },
            "id_station_address, address, coordinates, id_station",
            "id_station_address, address, point(lon::float8, lat::float8), id_station",
            "Довгота (lon) і широта (lat) окремими колонками — зберігаються як POINT(lon, lat).",
            "1,\"Prospect Peremohy, 1\",30.4,50.4,1"),

        new("kmda_station", "Станції КМДА",
            new[] { "id_kmda_station", "identifier", "id_station" },
            "id_kmda_station, identifier, id_station",
            "id_kmda_station, identifier, id_station",
            "Потрібна наявність станції в таблиці station.",
            "1,kmda-001,1"),

        new("saveecobot_station", "Станції SaveEcoBot",
            new[] { "id_saveecobot_station", "identifier", "id_station" },
            "id_saveecobot_station, identifier, id_station",
            "id_saveecobot_station, identifier, id_station",
            "Потрібна наявність станції в таблиці station.",
            "1,sb-001,1"),

        new("mqtt_server", "MQTT-сервери",
            new[] { "id_mqtt_server", "id_station", "uri" },
            "id_mqtt_server, id_station, uri",
            "id_mqtt_server, id_station, uri",
            "Потрібна наявність станції в таблиці station.",
            "1,1,mqtt://broker.example.com"),

        new("favorite_station", "Обрані станції",
            new[] { "id_favorite_station", "id_station", "id_user" },
            "id_favorite_station, id_station, id_user",
            "id_favorite_station, id_station, id_user",
            "Потрібна наявність станції в таблиці station.",
            "1,1,user-1"),

        new("station_measured_unit", "Параметри станцій",
            new[] { "id_trash", "id_station", "id_measured_unit" },
            "id_station, id_measured_unit",
            "id_station, id_measured_unit",
            "Перша колонка (id_trash) ігнорується — як у вашому файлі Station_Measured_Unit.",
            "1,1,6"),

        new("breakpoint", "Пороги категорій (BreakPoint)",
            new[] { "id_break_point", "category", "time_period", "calculation_type", "upper", "bottom", "id_measured_unit" },
            "id_break_point, category, time_period, calculation_type, \"upper\", bottom, id_measured_unit",
            @"id_break_point, category::category_type, time_period::time_period_type,
              calculation_type::calculation_type, ""upper""::numeric, bottom::numeric, id_measured_unit",
            "category / time_period / calculation_type — назви значень enum, наприклад Excellent, 24 Hr, AQI(US).",
            "1,Excellent,24 Hr,AQI(US),12,0,6"),

        new("measurement", "Вимірювання",
            new[] { "id_measurement", "created_at", "value", "id_measured_unit", "id_station" },
            "id_measurement, created_at, value, id_measured_unit, id_station",
            "id_measurement, created_at::timestamptz, value::numeric, id_measured_unit, id_station",
            "created_at — дата й час, наприклад 2025-01-01 02:00:00+02. Великі файли (мільйони рядків) завантажуються кілька хвилин.",
            "1,2025-01-01 02:00:00+02,12.5,6,1"),

        new("mqtt_server_message_unit", "MQTT-повідомлення",
            new[] { "id_mqtt_server_message_unit", "id_mqtt_server", "id_measured_unit", "message", "queue" },
            "id_mqtt_server_message_unit, id_mqtt_server, id_measured_unit, message, queue",
            "id_mqtt_server_message_unit, id_mqtt_server, id_measured_unit, message, queue",
            "Потрібні наявні записи в mqtt_server та measured_unit.",
            "1,1,6,pm25,station/1/pm25")
    };

    public static ImportSpec? Find(string? table) => All.FirstOrDefault(s => s.Table == table);
}
