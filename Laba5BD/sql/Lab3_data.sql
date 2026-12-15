--COPY Station(id_station, city, number, source_type, status) FROM 'C:\LABAS\postDB\station - station.csv' DELIMITER ',' CSV HEADER;
--select * from Station;
--COPY Measured_Unit(id_measured_unit, code, name, unit, description) FROM 'C:\LABAS\postDB\Measured_Unit.csv' DELIMITER ',' CSV HEADER;
--COPY Station_Address(id_station_address, address, coordinates, id_station) FROM 'C:\LABAS\postDB\station_address - station_address.csv' DELIMITER ',' CSV HEADER;
--COPY KMDA_Station(id_kmda_station, identifier, id_station) FROM 'C:\LABAS\postDB\kmda_station.csv' DELIMITER ',' CSV HEADER;
--COPY SaveEcoBot_Station(id_saveecobot_station, identifier, id_station) FROM 'C:\LABAS\postDB\SaveEcoBot_Station.csv' DELIMITER ',' CSV HEADER;
--COPY Favorite_Station(id_favorite_station, id_station, id_user) FROM 'C:\LABAS\postDB\favorite_station.csv' DELIMITER ',' CSV HEADER;
--COPY BreakPoint(id_break_point, category, time_period, calculation_type, upper, bottom, id_measured_unit) FROM 'C:\LABAS\postDB\BreakPoint - BreakPoint.csv' DELIMITER ',' CSV HEADER;
--COPY Measurement(id_measurement, created_at, value, id_measured_unit, id_station) FROM 'C:\LABAS\postDB\Measurement.csv' DELIMITER ',' CSV HEADER;

--COPY Station_Measured_Unit(id_station, id_measured_unit) FROM 'C:\LABAS\postDB\Station_Measured_Unit - Station_Measured_Unit.csv' DELIMITER ',' CSV HEADER;
----------------------------------
--COPY Measurement(id_measurement, created_at, value, id_measured_unit, id_station) FROM 'C:\LABAS\postDB\Measurement.csv' DELIMITER ',' CSV HEADER;

--Station
CREATE TEMP TABLE tmp_station (
    id VARCHAR, city VARCHAR, num VARCHAR, src_type INT, stat INT
);

COPY tmp_station FROM 'C:\LABAS\postDB\station.csv' DELIMITER ',' CSV HEADER;

INSERT INTO Station (id_station, city, number, source_type, status)
SELECT 
    id, city, num,
    CASE src_type WHEN 0 THEN 'SaveEcoBot'::source_type WHEN 1 THEN 'KMDA'::source_type WHEN 2 THEN 'MQTT server'::source_type END,
    CASE stat WHEN 0 THEN 'Active'::status_type WHEN 1 THEN 'Inactive'::status_type END
FROM tmp_station;

select * from Station LIMIT 10;

-- measure_unit

COPY Measured_Unit(id_measured_unit, code, name, unit, description) 
FROM 'C:\LABAS\postDB\Measured_Unit.csv' DELIMITER ',' CSV HEADER;

select * from Measured_Unit LIMIT 10;

--Station_Adress

CREATE TEMP TABLE tmp_station_address (
    id VARCHAR, addr TEXT, lon NUMERIC, lat NUMERIC, id_station VARCHAR
);

COPY tmp_station_address FROM 'C:\LABAS\postDB\station_address.csv' DELIMITER ',' CSV HEADER;

INSERT INTO Station_Address (id_station_address, address, coordinates, id_station)
SELECT 
    id, addr, point(lon, lat), id_station
FROM tmp_station_address;

select * from Measured_Unit LIMIT 10;

--KMDA_Station
COPY KMDA_Station(id_kmda_station, identifier, id_station) 
FROM 'C:\LABAS\postDB\kmda_station.csv' DELIMITER ',' CSV HEADER;

select * from KMDA_Station LIMIT 10;

--SaveEcoBot_Station
COPY SaveEcoBot_Station(id_saveecobot_station, identifier, id_station) 
FROM 'C:\LABAS\postDB\SaveEcoBot_Station.csv' DELIMITER ',' CSV HEADER;

select * from SaveEcoBot_Station LIMIT 10;

--MQ
--Favourite_Station
COPY Favorite_Station(id_favorite_station, id_station, id_user) 
FROM 'C:\LABAS\postDB\favorite_station.csv' DELIMITER ',' CSV HEADER;

select * from Favorite_Station LIMIT 10;

--Station_measure_unit
CREATE TEMP TABLE tmp_station_measured_unit (
    id_trash VARCHAR, id_station VARCHAR, id_measured_unit VARCHAR
);

COPY tmp_station_measured_unit FROM 'C:\LABAS\postDB\Station_Measured_Unit - Statio' DELIMITER ',' CSV HEADER;

INSERT INTO Station_Measured_Unit (id_station, id_measured_unit)
SELECT id_station, id_measured_unit FROM tmp_station_measured_unit;



