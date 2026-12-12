-- Runs once when the local af PostgreSQL container is created (docker-compose.yml).
-- Throwaway local development credentials; see deployments/af/appsettings/appsettings.Development.json.
CREATE ROLE commp_af_owner LOGIN PASSWORD 'dev_af_owner';
CREATE ROLE commp_af_app   LOGIN PASSWORD 'dev_af_app';
CREATE DATABASE commp_af OWNER commp_af_owner;
REVOKE CONNECT ON DATABASE commp_af FROM PUBLIC;
GRANT CONNECT ON DATABASE commp_af TO commp_af_app;
