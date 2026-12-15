namespace AirReports;


public static class ReportConfig
{
    // Коди показників у measured_unit.code (порівнюються у нижньому регістрі)
    public static readonly string[] Pm25Codes = { "pm2.5", "pm25", "pm2_5" };
    public static readonly string[] Pm10Codes = { "pm10" };
    public static readonly string[] So2Codes = { "so2" };
    public static readonly string[] CoCodes = { "co" };

    // Періоди порогів (enum time_period_type), які використовуються для оцінки ДОБОВОГО значення.
    // У AQI(US): PM2.5 — 24 Hr, CO — 8 Hr, SO2 — 1 Hr (нижчі категорії) + 24 Hr (дві найвищі).
    // 'Current' навмисно не включено.
    public static readonly string[] DailyPeriods = { "1 Hr", "8 Hr", "24 Hr" };

    // Система розрахунку (enum calculation_type): AQI(US), CAQI(EU) або EAQI(EU).
    // Для CO є лише AQI(US).
    public const string DailyCalculation = "AQI(US)";

    // Категорії (enum category_type), які вважаються «шкідливими» — для завдання 2 (ЛР7):
    // Poor = «Шкідливий», Very Poor = «Дуже шкідливий».
    public static readonly string[] HarmfulCategories = { "Poor", "Very Poor" };

    // У базі лише 2 міста, а адреси не містять області, тому область визначається за містом.
    // Додайте рядки, якщо з'являться нові станції в інших містах.
    // Той самий список використано в sql/03_powerbi_views.sql (vw_station).
    public const string RegionMapSql =
        "(VALUES ('Kyiv', 'Київська обл.'), ('Dnipro', 'Дніпропетровська обл.')) AS reg(city, oblast)";
}
