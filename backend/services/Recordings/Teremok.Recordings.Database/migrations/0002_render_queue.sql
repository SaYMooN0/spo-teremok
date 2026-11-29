ALTER TABLE published_role_items ADD COLUMN format text NOT NULL DEFAULT 'mp3'
    CHECK (format IN ('mp3', 'wav', 'ogg'));
ALTER TABLE published_role_items ALTER COLUMN format DROP DEFAULT;

ALTER TABLE render_jobs ADD COLUMN display_name text NOT NULL DEFAULT '';
ALTER TABLE render_jobs ADD COLUMN correlation_id text NOT NULL DEFAULT '';
ALTER TABLE render_jobs ADD COLUMN manifest jsonb NOT NULL DEFAULT '[]';
ALTER TABLE render_jobs ADD COLUMN reported_lease_token uuid;
ALTER TABLE render_jobs ADD COLUMN reported_result text;
ALTER TABLE render_jobs ALTER COLUMN display_name DROP DEFAULT;
ALTER TABLE render_jobs ALTER COLUMN correlation_id DROP DEFAULT;
ALTER TABLE render_jobs ALTER COLUMN manifest DROP DEFAULT;

CREATE INDEX ix_render_jobs_expired_leases ON render_jobs(lease_until) WHERE status = 'Running';
CREATE INDEX ix_render_jobs_public_work ON render_jobs(work_id, created_at, id) WHERE status = 'Succeeded';

CREATE TABLE user_display_names (
    user_id uuid PRIMARY KEY,
    display_name text NOT NULL,
    occurred_at timestamptz NOT NULL,
    event_id uuid NOT NULL
);
