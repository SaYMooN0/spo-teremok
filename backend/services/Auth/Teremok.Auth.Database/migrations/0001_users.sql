CREATE TABLE users (
    id uuid PRIMARY KEY, email_normalized text NOT NULL UNIQUE, display_name text NOT NULL,
    password_hash text NOT NULL, is_admin boolean NOT NULL DEFAULT false,
    email_confirmed boolean NOT NULL DEFAULT false, must_change_password boolean NOT NULL DEFAULT false,
    security_version integer NOT NULL DEFAULT 1, created_at timestamptz NOT NULL DEFAULT now()
);
CREATE TABLE refresh_sessions (
    id uuid PRIMARY KEY, user_id uuid NOT NULL REFERENCES users(id), token_hash text NOT NULL UNIQUE,
    expires_at timestamptz NOT NULL, revoked_at timestamptz
);
CREATE TABLE email_tokens (
    id uuid PRIMARY KEY, user_id uuid NOT NULL REFERENCES users(id), purpose text NOT NULL,
    token_hash text NOT NULL UNIQUE, expires_at timestamptz NOT NULL, used_at timestamptz
);
