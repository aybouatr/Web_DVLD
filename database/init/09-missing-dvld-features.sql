ALTER TABLE "People"
    ADD COLUMN IF NOT EXISTS "SecondName" VARCHAR(20),
    ADD COLUMN IF NOT EXISTS "ThirdName" VARCHAR(20);

UPDATE "People"
SET "SecondName" = COALESCE("SecondName", ''),
    "ThirdName" = COALESCE("ThirdName", '');

ALTER TABLE "People"
    ALTER COLUMN "SecondName" SET DEFAULT '',
    ALTER COLUMN "SecondName" SET NOT NULL,
    ALTER COLUMN "ThirdName" SET DEFAULT '',
    ALTER COLUMN "ThirdName" SET NOT NULL;

ALTER TABLE "Applications"
    ADD COLUMN IF NOT EXISTS "RelatedApplicationID" INTEGER NULL
        REFERENCES "Applications" ("ApplicationID") ON DELETE RESTRICT,
    ADD COLUMN IF NOT EXISTS "RelatedLicenseID" INTEGER NULL
        REFERENCES "Licenses" ("LicenseID") ON DELETE RESTRICT;

CREATE INDEX IF NOT EXISTS "IX_Applications_RelatedApplicationID"
    ON "Applications" ("RelatedApplicationID");
CREATE INDEX IF NOT EXISTS "IX_Applications_RelatedLicenseID"
    ON "Applications" ("RelatedLicenseID");

CREATE TABLE IF NOT EXISTS "PersonDocuments" (
    "PersonDocumentID" SERIAL PRIMARY KEY,
    "PersonID" INTEGER NOT NULL REFERENCES "People" ("PersonID") ON DELETE RESTRICT,
    "DocumentType" SMALLINT NOT NULL CHECK ("DocumentType" IN (1, 2, 3)),
    "DocumentReference" VARCHAR(250) NOT NULL,
    "ReviewStatus" SMALLINT NOT NULL CHECK ("ReviewStatus" IN (1, 2, 3)),
    "ReviewNotes" VARCHAR(500) NULL,
    "SubmittedAt" TIMESTAMPTZ NOT NULL,
    "SubmittedByUserID" INTEGER NOT NULL REFERENCES "Users" ("UserID") ON DELETE RESTRICT,
    "ReviewedAt" TIMESTAMPTZ NULL,
    "ReviewedByUserID" INTEGER NULL REFERENCES "Users" ("UserID") ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS "IX_PersonDocuments_PersonID_DocumentType_ReviewStatus"
    ON "PersonDocuments" ("PersonID", "DocumentType", "ReviewStatus");

ALTER TABLE "TestAppointments"
    ADD COLUMN IF NOT EXISTS "ApplicationID" INTEGER NULL
        REFERENCES "Applications" ("ApplicationID") ON DELETE RESTRICT;

UPDATE "TestAppointments" AS appointment
SET "ApplicationID" = local_application."ApplicationID"
FROM "LocalDrivingLicenseApplications" AS local_application
WHERE appointment."LocalDrivingLicenseApplicationID"
        = local_application."LocalDrivingLicenseApplicationID"
    AND appointment."ApplicationID" IS NULL;

ALTER TABLE "TestAppointments"
    ALTER COLUMN "ApplicationID" SET NOT NULL,
    ALTER COLUMN "LocalDrivingLicenseApplicationID" DROP NOT NULL;

DROP INDEX IF EXISTS "IX_TestAppointments_LocalApplication_TestType_Pending";
CREATE UNIQUE INDEX IF NOT EXISTS "IX_TestAppointments_Application_TestType_Pending"
    ON "TestAppointments" ("ApplicationID", "TestTypeID")
    WHERE "IsLocked" = FALSE;
