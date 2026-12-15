-- ============================================================
-- 01_indexes.sql  — виконати під admin_user в базі AirMesure_clone
-- Прискорює звіти (вибірки по станції / показнику / даті).
-- ============================================================
CREATE INDEX IF NOT EXISTS ix_measurement_station_unit_time
    ON measurement (id_station, id_measured_unit, created_at);

CREATE INDEX IF NOT EXISTS ix_measurement_created_at
    ON measurement (created_at);

CREATE INDEX IF NOT EXISTS ix_station_address_station
    ON station_address (id_station);

CREATE INDEX IF NOT EXISTS ix_breakpoint_unit
    ON breakpoint (id_measured_unit);

ANALYZE measurement;
