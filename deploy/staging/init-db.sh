#!/bin/sh
set -eu

GR8B_APP_ROLE_PASSWORD=$(cat /run/secrets/db_app_password)
test -n "$GR8B_APP_ROLE_PASSWORD"
export GR8B_APP_ROLE_PASSWORD

psql --set ON_ERROR_STOP=1 --username postgres --dbname "$POSTGRES_DB" <<'SQL'
\getenv app_role_password GR8B_APP_ROLE_PASSWORD
CREATE ROLE gr8b_runtime LOGIN PASSWORD :'app_role_password';
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
CREATE SCHEMA auth AUTHORIZATION postgres;
CREATE SCHEMA erp AUTHORIZATION postgres;
GRANT USAGE ON SCHEMA auth, erp TO gr8b_runtime;
ALTER DEFAULT PRIVILEGES IN SCHEMA auth, erp GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO gr8b_runtime;
ALTER DEFAULT PRIVILEGES IN SCHEMA auth, erp GRANT USAGE, SELECT ON SEQUENCES TO gr8b_runtime;
SQL
