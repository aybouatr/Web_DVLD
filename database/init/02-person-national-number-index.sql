-- Also run this script once on existing databases; Docker init scripts only run
-- automatically when PostgreSQL initializes an empty data directory.
CREATE UNIQUE INDEX IF NOT EXISTS "IX_People_NationalNo"
    ON "People" ("NationalNo");
