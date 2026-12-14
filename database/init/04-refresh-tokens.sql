-- Also run this script once on existing databases that predate authentication.
CREATE TABLE IF NOT EXISTS "RefreshTokens" (
    id SERIAL PRIMARY KEY,
    user_id INTEGER NOT NULL REFERENCES "Users" ("UserID") ON DELETE CASCADE,
    token_hash VARCHAR(64) NOT NULL UNIQUE,
    expires_at TIMESTAMPTZ NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    revoked_at TIMESTAMPTZ NULL
);

CREATE INDEX IF NOT EXISTS "IX_RefreshTokens_user_id" ON "RefreshTokens" (user_id);
