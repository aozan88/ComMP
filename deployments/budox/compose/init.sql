-- Runs once when the local budox PostgreSQL container is created (docker-compose.yml).
-- Throwaway local development credentials; see deployments/budox/appsettings/appsettings.Development.json.
CREATE ROLE commp_budox_owner LOGIN PASSWORD 'dev_budox_owner';
CREATE ROLE commp_budox_app   LOGIN PASSWORD 'dev_budox_app';
CREATE DATABASE commp_budox OWNER commp_budox_owner;
REVOKE CONNECT ON DATABASE commp_budox FROM PUBLIC;
GRANT CONNECT ON DATABASE commp_budox TO commp_budox_app;
