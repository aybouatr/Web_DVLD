ALTER TABLE "Tests"
    ADD COLUMN IF NOT EXISTS "TestScore" SMALLINT NULL;

ALTER TABLE "DetainedLicenses"
    ADD COLUMN IF NOT EXISTS "Reason" VARCHAR(500) NULL;

ALTER TABLE "TestTypes"
    ALTER COLUMN "TestTypeFees" DROP NOT NULL;

INSERT INTO "TestTypes" ("TestTypeID", "TestTypeTitle", "TestTypeDescription", "TestTypeFees")
VALUES
    (1, 'Vision Test', 'Vision screening', 10),
    (2, 'Theory Test', 'Traffic law and road safety examination', 20),
    (3, 'Practical Driving Test', 'Practical driving assessment', NULL)
ON CONFLICT ("TestTypeID") DO NOTHING;

SELECT setval(
    pg_get_serial_sequence('"TestTypes"', 'TestTypeID'),
    GREATEST((SELECT MAX("TestTypeID") FROM "TestTypes"), 1));

CREATE TABLE IF NOT EXISTS "TestTypeClassFees" (
    "TestTypeID" INTEGER NOT NULL REFERENCES "TestTypes" ("TestTypeID") ON DELETE RESTRICT,
    "LicenseClassID" INTEGER NOT NULL REFERENCES "LicenseClasses" ("LicenseClassID") ON DELETE RESTRICT,
    "Fees" DECIMAL(12, 4) NOT NULL CHECK ("Fees" >= 0),
    PRIMARY KEY ("TestTypeID", "LicenseClassID")
);

CREATE TABLE IF NOT EXISTS "InternationalLicenseSettings" (
    "SettingID" SMALLINT PRIMARY KEY CHECK ("SettingID" = 1),
    "ValidityYears" INTEGER NULL CHECK ("ValidityYears" IS NULL OR "ValidityYears" > 0)
);

INSERT INTO "InternationalLicenseSettings" ("SettingID", "ValidityYears")
VALUES (1, NULL)
ON CONFLICT ("SettingID") DO NOTHING;

CREATE TABLE IF NOT EXISTS "InternationalLicenses" (
    "InternationalLicenseID" SERIAL PRIMARY KEY,
    "ApplicationID" INTEGER NOT NULL REFERENCES "Applications" ("ApplicationID") ON DELETE RESTRICT,
    "DriverID" INTEGER NOT NULL REFERENCES "Drivers" ("DriverID") ON DELETE RESTRICT,
    "LicenseID" INTEGER NOT NULL REFERENCES "Licenses" ("LicenseID") ON DELETE RESTRICT,
    "IssueDate" TIMESTAMP(0) WITHOUT TIME ZONE NOT NULL,
    "ExpirationDate" TIMESTAMP(0) WITHOUT TIME ZONE NOT NULL,
    "IsActive" BOOLEAN NOT NULL DEFAULT TRUE,
    "CreatedByUserID" INTEGER NOT NULL REFERENCES "Users" ("UserID") ON DELETE RESTRICT
);

UPDATE "TestAppointments" AS appointment
SET "IsLocked" = TRUE
FROM "Tests" AS test
WHERE appointment."TestAppointmentID" = test."TestAppointmentID"
    AND appointment."IsLocked" = FALSE;

CREATE UNIQUE INDEX IF NOT EXISTS "IX_InternationalLicenses_ApplicationID"
    ON "InternationalLicenses" ("ApplicationID");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_Tests_TestAppointmentID"
    ON "Tests" ("TestAppointmentID");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_TestAppointments_LocalApplication_TestType_Pending"
    ON "TestAppointments" ("LocalDrivingLicenseApplicationID", "TestTypeID")
    WHERE "IsLocked" = FALSE;
CREATE UNIQUE INDEX IF NOT EXISTS "IX_DetainedLicenses_LicenseID_Active"
    ON "DetainedLicenses" ("LicenseID")
    WHERE "IsReleased" = FALSE;
CREATE UNIQUE INDEX IF NOT EXISTS "IX_InternationalLicenses_DriverID_Active"
    ON "InternationalLicenses" ("DriverID")
    WHERE "IsActive" = TRUE;
CREATE INDEX IF NOT EXISTS "IX_InternationalLicenses_LicenseID"
    ON "InternationalLicenses" ("LicenseID");
