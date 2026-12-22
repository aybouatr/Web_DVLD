-- System service catalog. Detailed fees were confirmed by the user on 2026-12-22.
-- Retakes also charge the test fee; releases also charge the detention fine.
-- Existing IDs, titles, and configured fees are preserved.
INSERT INTO "ApplicationTypes" ("ApplicationTypeID", "ApplicationTypeTitle", "ApplicationFees")
VALUES
    (1, 'New local driving license', 5.0000),
    (2, 'Renew driving license', 10.0000),
    (3, 'Replace lost driving license', 20.0000),
    (4, 'Replace damaged driving license', 20.0000),
    (5, 'Release detained driving license', 5.0000),
    (6, 'Issue international driving license', 20.0000),
    (7, 'Retake failed test', 5.0000)
ON CONFLICT ("ApplicationTypeID") DO NOTHING;

SELECT setval(
    pg_get_serial_sequence('"ApplicationTypes"', 'ApplicationTypeID'),
    GREATEST((SELECT MAX("ApplicationTypeID") FROM "ApplicationTypes"), 1)
);

-- Existing volumes can apply this script with make db-update before using the feature.
CREATE TABLE IF NOT EXISTS "ActivityLogs" (
    "ActivityLogID" SERIAL PRIMARY KEY,
    "UserID" INTEGER NOT NULL,
    "Action" VARCHAR(100) NOT NULL,
    "RecordID" INTEGER NULL,
    "OccurredAt" TIMESTAMPTZ NOT NULL
);
