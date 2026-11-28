CREATE TABLE takes (
    id uuid PRIMARY KEY, owner_id uuid NOT NULL, work_id uuid NOT NULL, role_id uuid NOT NULL,
    fragment_id uuid NOT NULL, name text NOT NULL CHECK(length(name) BETWEEN 1 AND 80), object_key text NOT NULL UNIQUE,
    format text NOT NULL CHECK(format IN ('mp3','wav','ogg')), duration_ms bigint NOT NULL CHECK(duration_ms>0 AND duration_ms<=240250),
    byte_size bigint NOT NULL CHECK(byte_size>0), created_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_takes_owner_role ON takes(owner_id,role_id,created_at,id);
CREATE TABLE publication_operations (
    id uuid PRIMARY KEY, owner_id uuid NOT NULL, role_id uuid NOT NULL, status text NOT NULL,
    delete_selected boolean NOT NULL DEFAULT false, idempotency_key text NOT NULL, request_hash text NOT NULL,
    error_code text, created_at timestamptz NOT NULL DEFAULT now(), UNIQUE(owner_id,idempotency_key)
);
CREATE TABLE publication_items (
    operation_id uuid NOT NULL REFERENCES publication_operations(id), fragment_id uuid NOT NULL,
    take_id uuid NOT NULL, snapshot_key text NOT NULL, duration_ms bigint NOT NULL,
    PRIMARY KEY(operation_id,fragment_id)
);
CREATE TABLE object_deletions (object_key text PRIMARY KEY, next_attempt_at timestamptz NOT NULL DEFAULT now(), attempts integer NOT NULL DEFAULT 0);
