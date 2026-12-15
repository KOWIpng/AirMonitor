-- ============================================================
-- 03_powerbi_views.sql — виконати під admin_user в базі AirMesure_clone
-- Представлення (views) — "зіркова схема" для Power BI.
-- ============================================================

-- Станція (Dimension)
CREATE OR REPLACE VIEW vw_station AS
SELECT TRIM(s.id_station)                                AS station_id,
       s.number                                          AS station_number,
       'Станція № ' || COALESCE(s.number, '')            AS station_name,
       s.city                                            AS city,
       s.status::text                                    AS status,
       s.source_type::text                               AS source_type,
       a.address                                         AS address,
       COALESCE(reg.oblast, s.city)                      AS oblast,
       f.connected_at                                    AS connected_at
FROM station s
-- у базі лише міста Kyiv та Dnipro, область визначаємо за містом (додайте рядки за потреби)
LEFT JOIN (VALUES ('Kyiv', 'Київська обл.'), ('Dnipro', 'Дніпропетровська обл.')) AS reg(city, oblast)
       ON reg.city = s.city
LEFT JOIN LATERAL (
    SELECT sa.address FROM station_address sa WHERE sa.id_station = s.id_station LIMIT 1
) a ON TRUE
LEFT JOIN LATERAL (
    SELECT MIN(m.created_at) AS connected_at FROM measurement m WHERE m.id_station = s.id_station
) f ON TRUE;

-- Показник (Dimension)
CREATE OR REPLACE VIEW vw_parameter AS
SELECT TRIM(id_measured_unit) AS parameter_id,
       code,
       name,
       unit
FROM measured_unit;

-- Які параметри надає кожна станція (для звіту "Список підключених станцій")
CREATE OR REPLACE VIEW vw_station_parameter AS
SELECT st.station_id,
       st.station_name,
       st.city,
       st.address,
       st.status,
       st.connected_at,
       p.parameter_id,
       p.name  AS parameter_name,
       p.unit  AS parameter_unit
FROM station_measured_unit smu
JOIN vw_station   st ON st.station_id   = TRIM(smu.id_station)
JOIN vw_parameter p  ON p.parameter_id  = TRIM(smu.id_measured_unit);

-- Факт: добові агрегати (замість мільйонів сирих вимірювань).
-- Середнє за довільний період у Power BI = SUM(sum_value) / SUM(cnt).
CREATE OR REPLACE VIEW vw_daily_stats AS
SELECT TRIM(m.id_station)        AS station_id,
       TRIM(m.id_measured_unit)  AS parameter_id,
       m.created_at::date        AS measure_date,
       MIN(m.value)              AS min_value,
       MAX(m.value)              AS max_value,
       SUM(m.value)              AS sum_value,
       COUNT(m.value)            AS cnt
FROM measurement m
GROUP BY 1, 2, 3;

-- Факт: категорія середньодобового значення (для кругових/стовпчикових діаграм ЛР7)
-- Пороги: AQI(US); періоди 1 Hr / 8 Hr / 24 Hr (PM2.5 — 24 Hr, CO — 8 Hr, SO2 — 1 Hr + 24 Hr)
CREATE OR REPLACE VIEW vw_daily_category AS
SELECT d.station_id,
       d.parameter_id,
       d.measure_date,
       ROUND(d.sum_value / NULLIF(d.cnt, 0), 2) AS avg_value,
       c.category::text                         AS category,
       c.category_order
FROM vw_daily_stats d
JOIN LATERAL (
    SELECT bp.category,
           array_position(enum_range(NULL::category_type), bp.category) AS category_order
    FROM breakpoint bp
    WHERE TRIM(bp.id_measured_unit) = d.parameter_id
      AND bp.time_period::text IN ('1 Hr', '8 Hr', '24 Hr')
      AND bp.calculation_type::text = 'AQI(US)'
      AND COALESCE(bp.bottom, 0) <= d.sum_value / NULLIF(d.cnt, 0)
    ORDER BY COALESCE(bp.bottom, 0) DESC
    LIMIT 1
) c ON TRUE;

-- Права: GRANT ... ON ALL TABLES не діє на об'єкти, створені пізніше — видаємо явно
GRANT SELECT ON vw_station, vw_parameter, vw_station_parameter, vw_daily_stats, vw_daily_category
    TO read_only_user;
