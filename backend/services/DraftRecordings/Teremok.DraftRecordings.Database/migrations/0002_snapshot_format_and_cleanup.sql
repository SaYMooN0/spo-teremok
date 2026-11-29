ALTER TABLE publication_items ADD COLUMN format text NOT NULL CHECK(format IN ('mp3', 'wav', 'ogg'));
CREATE INDEX ix_object_deletions_due ON object_deletions(next_attempt_at, object_key);
