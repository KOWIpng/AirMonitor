SELECT 
    s.id_station, 
    s.status, 
    s.city, 
    sa.address, 
    MIN(m.created_at) AS first_measurement, 
    MAX(m.created_at) AS last_measurement
FROM Station s
LEFT JOIN Station_Address sa ON s.id_station = sa.id_station
LEFT JOIN Measurement m ON s.id_station = m.id_station
GROUP BY s.id_station, sa.address;
--2
SELECT 
    s.id_station, 
    m.created_at, 
    mu.name AS parameter_name, 
    m.value, 
    mu.unit
FROM Measurement m
JOIN Station s ON m.id_station = s.id_station
JOIN Measured_Unit mu ON m.id_measured_unit = mu.id_measured_unit
WHERE s.city = 'Kyiv' 
  AND m.created_at BETWEEN '2025-01-01 00:00:00' AND '2025-01-01 23:59:59'
ORDER BY  s.id_station, m.created_at;
--3
SELECT 
    mu.name AS parameter_name, 
    COUNT(m.id_measurement) AS total_measurements, 
     ROUND (MIN(m.value),2) AS min_value, 
     ROUND (MAX(m.value),2) AS max_value, 
    ROUND(AVG(m.value), 2) AS avg_value
FROM Measurement m
JOIN Measured_Unit mu ON m.id_measured_unit = mu.id_measured_unit
WHERE m.id_station = '18' --  потрібний ID станції
  AND m.created_at BETWEEN '2025-01-01 00:00:00' AND '2025-12-31 23:59:59'
GROUP BY mu.name;
--4
SELECT 
    s.city, 
    sa.address, 
    STRING_AGG(mu.name, ', ') AS available_parameters
FROM Station s
LEFT JOIN Station_Address sa ON s.id_station = sa.id_station
JOIN Station_Measured_Unit smu ON s.id_station = smu.id_station
JOIN Measured_Unit mu ON smu.id_measured_unit = mu.id_measured_unit
GROUP BY s.id_station, s.city, sa.address;
--5
SELECT 
    mu.name AS parameter_name, 
    bp.category, 
    bp.bottom, 
    bp.upper
FROM BreakPoint bp
JOIN Measured_Unit mu ON bp.id_measured_unit = mu.id_measured_unit
ORDER BY mu.name, bp.bottom;