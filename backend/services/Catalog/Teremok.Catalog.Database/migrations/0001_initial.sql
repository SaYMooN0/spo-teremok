CREATE TABLE works (
    id uuid PRIMARY KEY, import_key text UNIQUE, title text NOT NULL, author text NOT NULL,
    description text NOT NULL DEFAULT '', status text NOT NULL CHECK (status IN ('Draft','Published')),
    draft_document jsonb NOT NULL, content_ready boolean NOT NULL DEFAULT false,
    published_at timestamptz, created_at timestamptz NOT NULL DEFAULT now(), updated_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_works_public ON works(published_at,id) WHERE status='Published' AND content_ready;
