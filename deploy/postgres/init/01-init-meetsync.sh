#!/bin/sh
set -eu

psql -v ON_ERROR_STOP=1 \
     --username "$POSTGRES_USER" \
     --dbname "$POSTGRES_DB" \
     -v migrator_pass="$PG_MIGRATOR_PASSWORD" \
     -v booking_pass="$PG_BOOKING_PASSWORD" \
     -v access_app_pass="$PG_ACCESS_APP_PASSWORD" \
     -v audit_writer_pass="$PG_AUDIT_WRITER_PASSWORD" \
     -v cleaning_pass="$PG_CLEANING_PASSWORD" \
     -v backup_pass="$PG_BACKUP_PASSWORD" <<'EOSQL'

-- 1. Required extensions (btree_gist for EXCLUDE USING gist, pgcrypto for UUID/hashes)
CREATE EXTENSION IF NOT EXISTS btree_gist;
CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- 2. Harden default privileges
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
REVOKE CONNECT ON DATABASE meetsync_db FROM PUBLIC;

-- 3. Create isolated database roles
CREATE ROLE role_migrator     LOGIN PASSWORD :'migrator_pass';
CREATE ROLE role_booking      LOGIN PASSWORD :'booking_pass';
CREATE ROLE role_access_app   LOGIN PASSWORD :'access_app_pass';
CREATE ROLE role_audit_writer LOGIN PASSWORD :'audit_writer_pass';
CREATE ROLE role_cleaning     LOGIN PASSWORD :'cleaning_pass';
CREATE ROLE role_backup       LOGIN REPLICATION PASSWORD :'backup_pass';

-- Allow database connection only to dedicated roles
GRANT CONNECT ON DATABASE meetsync_db TO
    role_migrator,
    role_booking,
    role_access_app,
    role_audit_writer,
    role_cleaning,
    role_backup;

-- 4. Create bounded-context schemas owned by role_migrator (for EF Core 11 migrations)
CREATE SCHEMA booking      AUTHORIZATION role_migrator;
CREATE SCHEMA access_audit AUTHORIZATION role_migrator;
CREATE SCHEMA cleaning     AUTHORIZATION role_migrator;

-- Restrict search_path per role to prevent accidental cross-schema queries
ALTER ROLE role_booking      SET search_path TO booking, public;
ALTER ROLE role_access_app   SET search_path TO access_audit, public;
ALTER ROLE role_audit_writer SET search_path TO access_audit, public;
ALTER ROLE role_cleaning     SET search_path TO cleaning, public;

-- Enforce UTC session timezone at database level (NFR-20)
ALTER DATABASE meetsync_db SET timezone TO 'UTC';

-- 5. Schema-level USAGE permissions (strict Database-per-Service isolation)
GRANT USAGE ON SCHEMA booking      TO role_booking;
GRANT USAGE ON SCHEMA access_audit TO role_access_app, role_audit_writer;
GRANT USAGE ON SCHEMA cleaning     TO role_cleaning;

-- 6. Default privileges for tables/sequences created later by role_migrator (EF Core 11)
-- Booking service: SELECT, INSERT, UPDATE (DELETE only on outbox_messages granted in migration)
ALTER DEFAULT PRIVILEGES FOR ROLE role_migrator IN SCHEMA booking
    GRANT SELECT, INSERT, UPDATE ON TABLES TO role_booking;
ALTER DEFAULT PRIVILEGES FOR ROLE role_migrator IN SCHEMA booking
    GRANT USAGE, SELECT ON SEQUENCES TO role_booking;

-- Access service: operational tables get SELECT, INSERT, UPDATE
-- Note: audit table will explicitly revoke INSERT/UPDATE/DELETE from role_access_app
-- and grant INSERT-only to role_audit_writer in the access_audit EF Core migration (NFR-12, NFR-18).
ALTER DEFAULT PRIVILEGES FOR ROLE role_migrator IN SCHEMA access_audit
    GRANT SELECT, INSERT, UPDATE ON TABLES TO role_access_app;
ALTER DEFAULT PRIVILEGES FOR ROLE role_migrator IN SCHEMA access_audit
    GRANT USAGE, SELECT ON SEQUENCES TO role_access_app;

-- Cleaning worker: SELECT, INSERT, UPDATE (DELETE on outbox/inbox granted in migration)
ALTER DEFAULT PRIVILEGES FOR ROLE role_migrator IN SCHEMA cleaning
    GRANT SELECT, INSERT, UPDATE ON TABLES TO role_cleaning;
ALTER DEFAULT PRIVILEGES FOR ROLE role_migrator IN SCHEMA cleaning
    GRANT USAGE, SELECT ON SEQUENCES TO role_cleaning;

-- Backup agent: read-only access across all schemas + REPLICATION (no write/modify rights)
GRANT pg_read_all_data TO role_backup;

EOSQL