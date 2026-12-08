-- A person can have at most one user account. Run once on existing databases.
-- Resolve any existing duplicate PersonID values before applying this index.
CREATE UNIQUE INDEX IF NOT EXISTS "IX_Users_PersonID"
    ON "Users" ("PersonID");
