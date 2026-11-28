CREATE TABLE published_roles (id uuid PRIMARY KEY, owner_id uuid NOT NULL, display_name text NOT NULL, work_id uuid NOT NULL, role_id uuid NOT NULL, created_at timestamptz NOT NULL DEFAULT now());
CREATE INDEX ix_published_roles_work ON published_roles(work_id,role_id);
CREATE TABLE published_role_items (publication_id uuid NOT NULL REFERENCES published_roles(id), fragment_id uuid NOT NULL, object_key text NOT NULL, duration_ms bigint NOT NULL, PRIMARY KEY(publication_id,fragment_id));
CREATE TABLE render_jobs (
    id uuid PRIMARY KEY, owner_id uuid NOT NULL, work_id uuid NOT NULL,
    status text NOT NULL CHECK(status IN ('Queued','Running','Succeeded','Failed')),
    format text NOT NULL CHECK(format IN ('mp3','wav','ogg')), split_by_segment boolean NOT NULL,
    idempotency_key text NOT NULL, request_hash text NOT NULL, attempt integer NOT NULL DEFAULT 0,
    next_attempt_at timestamptz NOT NULL DEFAULT now(), lease_token uuid, lease_until timestamptz,
    error_code text, created_at timestamptz NOT NULL DEFAULT now(), completed_at timestamptz, UNIQUE(owner_id,idempotency_key)
);
CREATE INDEX ix_render_jobs_queue ON render_jobs(status,next_attempt_at,created_at);
CREATE INDEX ix_render_jobs_owner ON render_jobs(owner_id,created_at,id);
CREATE TABLE render_selections (job_id uuid NOT NULL REFERENCES render_jobs(id), role_id uuid NOT NULL, publication_id uuid NOT NULL REFERENCES published_roles(id), PRIMARY KEY(job_id,role_id));
CREATE TABLE render_outputs (job_id uuid NOT NULL REFERENCES render_jobs(id), position integer NOT NULL, segment_id uuid, object_key text NOT NULL, format text NOT NULL, duration_ms bigint NOT NULL, byte_size bigint NOT NULL, PRIMARY KEY(job_id,position));
CREATE TABLE object_deletions (object_key text PRIMARY KEY, next_attempt_at timestamptz NOT NULL DEFAULT now(), attempts integer NOT NULL DEFAULT 0);
