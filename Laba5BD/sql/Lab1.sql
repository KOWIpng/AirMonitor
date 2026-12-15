DROP TABLE IF EXISTS Favorite_Station CASCADE;
DROP TABLE IF EXISTS BreakPoint CASCADE;
DROP TABLE IF EXISTS Station_Measured_Unit CASCADE;
DROP TABLE IF EXISTS Measurement CASCADE;
DROP TABLE IF EXISTS MQTT_Server_Message_Unit CASCADE;
DROP TABLE IF EXISTS MQTT_Server CASCADE;
DROP TABLE IF EXISTS SaveEcoBot_Station CASCADE;
DROP TABLE IF EXISTS KMDA_Station CASCADE;
DROP TABLE IF EXISTS Station_Address CASCADE;
DROP TABLE IF EXISTS Measured_Unit CASCADE;
DROP TABLE IF EXISTS Station CASCADE;

DROP TYPE IF EXISTS calculation_type;
DROP TYPE IF EXISTS time_period_type;
DROP TYPE IF EXISTS category_type;
DROP TYPE IF EXISTS status_type;
DROP TYPE IF EXISTS source_type;

CREATE TYPE source_type AS ENUM ('SaveEcoBot', 'KMDA', 'MQTT server');
CREATE TYPE status_type AS ENUM ('Active', 'Inactive');
CREATE TYPE category_type AS ENUM ('Excellent', 'Fine', 'Moderate', 'Poor', 'Very Poor', 'Severe');
CREATE TYPE time_period_type AS ENUM ('Current', '1 Hr', '8 Hr', '24 Hr');
CREATE TYPE calculation_type AS ENUM ('AQI(US)', 'CAQI(EU)', 'EAQI(EU)');

CREATE TABLE Station (
    id_station CHAR(255) PRIMARY KEY,
    city VARCHAR(255) NOT NULL,
    number VARCHAR(50),
    status status_type NOT NULL,
    source_type source_type NOT NULL
);

CREATE TABLE Measured_Unit (
    id_measured_unit CHAR(255) PRIMARY KEY,
    code VARCHAR(50) NOT NULL UNIQUE,
    name VARCHAR(255) NOT NULL,
    unit VARCHAR(50) NOT NULL,
    description TEXT
);

CREATE TABLE Station_Address (
    id_station_address CHAR(255) PRIMARY KEY,
    id_station CHAR(255) NOT NULL REFERENCES Station(id_station) ON DELETE CASCADE,
    address TEXT,
    --  тип POINT для зберігання (довгота, широта)
    coordinates POINT 
);

CREATE TABLE KMDA_Station (
    id_kmda_station CHAR(255) PRIMARY KEY,
    id_station CHAR(255) NOT NULL REFERENCES Station(id_station) ON DELETE CASCADE,
    identifier VARCHAR(255) NOT NULL
);

CREATE TABLE SaveEcoBot_Station (
    id_saveecobot_station CHAR(255) PRIMARY KEY,
    id_station CHAR(255) NOT NULL REFERENCES Station(id_station) ON DELETE CASCADE,
    identifier VARCHAR(255) NOT NULL
);

CREATE TABLE MQTT_Server (
    id_mqtt_server CHAR(255) PRIMARY KEY,
    id_station CHAR(255) NOT NULL REFERENCES Station(id_station) ON DELETE CASCADE,
    uri VARCHAR(255) NOT NULL
);

CREATE TABLE MQTT_Server_Message_Unit (
    id_mqtt_server_message_unit CHAR(255) PRIMARY KEY,
    id_mqtt_server CHAR(255) NOT NULL REFERENCES MQTT_Server(id_mqtt_server) ON DELETE CASCADE,
    id_measured_unit CHAR(255) NOT NULL REFERENCES Measured_Unit(id_measured_unit) ON DELETE CASCADE,
    message TEXT,
    queue VARCHAR(255) NOT NULL
);

CREATE TABLE Measurement (
    id_measurement CHAR(255) PRIMARY KEY,
    created_at TIMESTAMP WITH TIME ZONE,
    value NUMERIC NOT NULL,
    id_station CHAR(255) NOT NULL REFERENCES Station(id_station) ON DELETE CASCADE,
    id_measured_unit CHAR(255) NOT NULL REFERENCES Measured_Unit(id_measured_unit) ON DELETE CASCADE
);

-- Таблиця-зв'язка 
CREATE TABLE Station_Measured_Unit (
    id_station CHAR(255) NOT NULL REFERENCES Station(id_station) ON DELETE CASCADE,
    id_measured_unit CHAR(255) NOT NULL REFERENCES Measured_Unit(id_measured_unit) ON DELETE CASCADE,
    PRIMARY KEY (id_station, id_measured_unit)
);

CREATE TABLE BreakPoint (
    id_break_point CHAR(255) PRIMARY KEY,
    category category_type NOT NULL,
    time_period time_period_type NOT NULL,
    calculation_type calculation_type NOT NULL,
    bottom NUMERIC NOT NULL,
    upper NUMERIC NOT NULL,
    id_measured_unit CHAR(255) NOT NULL REFERENCES Measured_Unit(id_measured_unit) ON DELETE CASCADE
);

CREATE TABLE Favorite_Station (
    id_favorite_station CHAR(255) PRIMARY KEY,
    id_user CHAR(255) NOT NULL, 
    id_station CHAR(255) NOT NULL REFERENCES Station(id_station) ON DELETE CASCADE
);