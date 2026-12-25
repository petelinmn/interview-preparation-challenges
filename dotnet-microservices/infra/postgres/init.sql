-- Одна учебная инстанция PostgreSQL, но отдельная база на каждый сервис:
-- сервисы не ходят в чужие базы (database per service).
CREATE DATABASE identity;
CREATE DATABASE catalog;
CREATE DATABASE ordering;
CREATE DATABASE payment;
