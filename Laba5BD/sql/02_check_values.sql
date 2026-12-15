-- ============================================================
-- 02_check_values.sql — виконайте ПЕРЕД запуском звітів і
-- перенесіть значення у Services/ReportConfig.cs
-- ============================================================

-- 1. Які коди мають показники (PM2.5, PM10, SO2, CO)?  → Pm25Codes, Pm10Codes, So2Codes, CoCodes
SELECT TRIM(id_measured_unit) AS id, code, name, unit FROM measured_unit ORDER BY code;

-- 2. Значення enum-типів
SELECT 'category_type'    AS enum_type, unnest(enum_range(NULL::category_type))::text    AS value;
SELECT 'time_period_type' AS enum_type, unnest(enum_range(NULL::time_period_type))::text AS value;
SELECT 'calculation_type' AS enum_type, unnest(enum_range(NULL::calculation_type))::text AS value;

-- 3. Які комбінації період/розрахунок реально є в порогах → DailyPeriods, DailyCalculation
SELECT DISTINCT time_period::text, calculation_type::text FROM breakpoint ORDER BY 1, 2;

-- 4. Пороги для діб (приклад: підставте своє значення періоду)
SELECT TRIM(b.id_measured_unit) AS unit_id, mu.code, b.category::text, b.bottom, b.upper
FROM breakpoint b
JOIN measured_unit mu ON mu.id_measured_unit = b.id_measured_unit
ORDER BY mu.code, b.time_period::text, b.bottom;

-- 5. Формат адрес: область береться як текст до першої коми
SELECT address FROM station_address LIMIT 10;
SELECT DISTINCT TRIM(split_part(address, ',', 1)) AS oblast FROM station_address ORDER BY 1;

-- 6. Діапазон дат вимірювань
SELECT MIN(created_at), MAX(created_at), COUNT(*) FROM measurement;
