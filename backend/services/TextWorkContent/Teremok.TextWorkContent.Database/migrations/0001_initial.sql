CREATE TABLE works (id uuid PRIMARY KEY, title text NOT NULL, published_at timestamptz NOT NULL);
CREATE TABLE roles (id uuid PRIMARY KEY, work_id uuid NOT NULL REFERENCES works(id), name text NOT NULL, position integer NOT NULL, UNIQUE(work_id,position));
CREATE TABLE segments (id uuid PRIMARY KEY, work_id uuid NOT NULL REFERENCES works(id), title text NOT NULL, position integer NOT NULL, UNIQUE(work_id,position));
CREATE TABLE fragments (id uuid PRIMARY KEY, segment_id uuid NOT NULL REFERENCES segments(id), role_id uuid NOT NULL REFERENCES roles(id), text text NOT NULL, position integer NOT NULL, word_count integer NOT NULL CHECK(word_count>0), UNIQUE(segment_id,position));
CREATE INDEX ix_fragments_role ON fragments(role_id);
