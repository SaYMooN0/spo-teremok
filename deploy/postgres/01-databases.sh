#!/bin/sh
set -eu

if ! psql --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" -v ON_ERROR_STOP=1 \
  -v auth_password="$AUTH_DB_PASSWORD" -v catalog_password="$CATALOG_DB_PASSWORD" \
  -v content_password="$CONTENT_DB_PASSWORD" -v drafts_password="$DRAFTS_DB_PASSWORD" \
  -v recordings_password="$RECORDINGS_DB_PASSWORD" >/dev/null 2>&1 <<'SQL'
CREATE ROLE auth LOGIN PASSWORD :'auth_password';
CREATE ROLE catalog LOGIN PASSWORD :'catalog_password';
CREATE ROLE content LOGIN PASSWORD :'content_password';
CREATE ROLE drafts LOGIN PASSWORD :'drafts_password';
CREATE ROLE recordings LOGIN PASSWORD :'recordings_password';
CREATE DATABASE auth OWNER auth;
CREATE DATABASE catalog OWNER catalog;
CREATE DATABASE content OWNER content;
CREATE DATABASE drafts OWNER drafts;
CREATE DATABASE recordings OWNER recordings;
REVOKE CONNECT ON DATABASE auth, catalog, content, drafts, recordings FROM PUBLIC;
SQL
then
  printf 'infra: PostgreSQL application database initialization failed\n' >&2
  exit 1
fi
printf 'infra: PostgreSQL application databases ready\n'
