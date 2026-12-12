#!/bin/sh
# Runs once when the product's PostgreSQL volume is created. Owner role runs migrations;
# the API connects as the runtime role, which the migrator grants data privileges only.
set -eu
: "${COMMP_PRODUCT:?}" "${COMMP_OWNER_PASSWORD:?}" "${COMMP_APP_PASSWORD:?}"
psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" \
  -v db="commp_${COMMP_PRODUCT}" -v owner="commp_${COMMP_PRODUCT}_owner" -v app="commp_${COMMP_PRODUCT}_app" \
  -v owner_pw="$COMMP_OWNER_PASSWORD" -v app_pw="$COMMP_APP_PASSWORD" <<'SQL'
CREATE ROLE :"owner" LOGIN PASSWORD :'owner_pw';
CREATE ROLE :"app" LOGIN PASSWORD :'app_pw';
CREATE DATABASE :"db" OWNER :"owner";
REVOKE CONNECT ON DATABASE :"db" FROM PUBLIC;
GRANT CONNECT ON DATABASE :"db" TO :"app";
SQL
