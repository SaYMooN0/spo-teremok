ALTER TABLE refresh_sessions
    ADD COLUMN previous_token_hash text,
    ADD COLUMN previous_valid_until timestamptz;
CREATE UNIQUE INDEX refresh_sessions_previous_token_hash_idx
    ON refresh_sessions (previous_token_hash) WHERE previous_token_hash IS NOT NULL;
CREATE INDEX refresh_sessions_active_user_idx
    ON refresh_sessions (user_id) WHERE revoked_at IS NULL;

ALTER TABLE email_tokens
    ADD COLUMN created_at timestamptz NOT NULL DEFAULT now(),
    ADD COLUMN next_delivery_at timestamptz NOT NULL DEFAULT now(),
    ADD COLUMN delivery_attempts integer NOT NULL DEFAULT 0,
    ADD COLUMN delivered_at timestamptz;
CREATE INDEX email_tokens_user_purpose_idx ON email_tokens (user_id, purpose, created_at DESC);
CREATE INDEX email_tokens_pending_delivery_idx
    ON email_tokens (next_delivery_at) WHERE used_at IS NULL AND delivered_at IS NULL;
