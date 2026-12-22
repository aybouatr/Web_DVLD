-- Fresh-database schema. PostgreSQL's Docker entrypoint runs this file only
-- when the data directory is initialized for the first time.
CREATE TABLE "Countries"(
    "CountryID" SERIAL NOT NULL,
    "CountryName" VARCHAR(50) NOT NULL,
    "Flag" VARCHAR(150)
);
ALTER TABLE "Countries" ADD PRIMARY KEY ("CountryID");

CREATE TABLE "People"(
    "PersonID" SERIAL NOT NULL,
    "NationalNo" VARCHAR(20) NOT NULL,
    "FirstName" VARCHAR(20) NOT NULL,
    "LastName" VARCHAR(20) NOT NULL,
    "DateOfBirth" TIMESTAMP(0) WITHOUT TIME ZONE NOT NULL,
    "Gendor" SMALLINT NOT NULL,
    "Address" VARCHAR(500) NOT NULL,
    "Phone" VARCHAR(20) NOT NULL,
    "Email" VARCHAR(50) NULL,
    "NationalityCountryID" INTEGER NOT NULL,
    "ImagePath" VARCHAR(250) NULL
);
ALTER TABLE "People" ADD PRIMARY KEY ("PersonID");

CREATE TABLE "Users" (
    "UserID" SERIAL PRIMARY KEY,
    "PersonID" INTEGER NOT NULL,
    "UserName" VARCHAR(40) NOT NULL,
    "PasswordHash" VARCHAR(500) NOT NULL,
    "Role" VARCHAR(20) NOT NULL DEFAULT 'Employee',
    "IsActive" BOOLEAN NOT NULL DEFAULT TRUE,
    CONSTRAINT "FK_Users_People_PersonID"
        FOREIGN KEY ("PersonID") REFERENCES "People" ("PersonID") ON DELETE RESTRICT
);
CREATE UNIQUE INDEX "IX_Users_UserName" ON "Users" ("UserName");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_Users_PersonID" ON "Users" ("PersonID");

-- Historical actor IDs are intentionally not foreign keys to Users.
CREATE TABLE "ActivityLogs" (
    "ActivityLogID" SERIAL PRIMARY KEY,
    "UserID" INTEGER NOT NULL,
    "Action" VARCHAR(100) NOT NULL,
    "RecordID" INTEGER NULL,
    "OccurredAt" TIMESTAMPTZ NOT NULL
);

CREATE TABLE "RefreshTokens" (
    id SERIAL PRIMARY KEY,
    user_id INTEGER NOT NULL REFERENCES "Users" ("UserID") ON DELETE CASCADE,
    token_hash VARCHAR(64) NOT NULL UNIQUE,
    expires_at TIMESTAMPTZ NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    revoked_at TIMESTAMPTZ NULL
);
CREATE INDEX IF NOT EXISTS "IX_RefreshTokens_user_id" ON "RefreshTokens" (user_id);

CREATE TABLE "Drivers"(
    "DriverID" SERIAL NOT NULL,
    "PersonID" INTEGER NOT NULL,
    "CreatedByUserID" INTEGER NOT NULL,
    "CreatedDate" TIMESTAMP(0) WITHOUT TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP
);
ALTER TABLE "Drivers" ADD PRIMARY KEY ("DriverID");

CREATE TABLE "LicenseClasses"(
    "LicenseClassID" SERIAL NOT NULL,
    "ClassName" VARCHAR(50) NOT NULL,
    "ClassDescription" VARCHAR(500) NULL,
    "MinimumAllowedAge" SMALLINT NOT NULL,
    "DefaultValidityLength" SMALLINT NOT NULL,
    "ClassFees" DECIMAL(12, 4) NOT NULL
);
ALTER TABLE "LicenseClasses" ADD PRIMARY KEY ("LicenseClassID");

CREATE TABLE "ApplicationTypes"(
    "ApplicationTypeID" SERIAL NOT NULL,
    "ApplicationTypeTitle" VARCHAR(150) NOT NULL,
    "ApplicationFees" DECIMAL(12, 4) NOT NULL
);
ALTER TABLE "ApplicationTypes" ADD PRIMARY KEY ("ApplicationTypeID");

CREATE TABLE "Applications"(
    "ApplicationID" SERIAL NOT NULL,
    "ApplicantPersonID" INTEGER NOT NULL,
    "ApplicationDate" TIMESTAMP(0) WITHOUT TIME ZONE NOT NULL,
    "ApplicationTypeID" INTEGER NOT NULL,
    "ApplicationStatus" SMALLINT NOT NULL,
    "LastStatusDate" TIMESTAMP(0) WITHOUT TIME ZONE NOT NULL,
    "PaidFees" DECIMAL(12, 4) NOT NULL,
    "CreatedByUserID" INTEGER NOT NULL
);
ALTER TABLE "Applications" ADD PRIMARY KEY ("ApplicationID");

CREATE TABLE "LocalDrivingLicenseApplications"(
    "LocalDrivingLicenseApplicationID" SERIAL NOT NULL,
    "ApplicationID" INTEGER NOT NULL,
    "LicenseClassID" INTEGER NOT NULL
);
ALTER TABLE "LocalDrivingLicenseApplications"
    ADD PRIMARY KEY ("LocalDrivingLicenseApplicationID");

CREATE TABLE "TestTypes"(
    "TestTypeID" SERIAL NOT NULL,
    "TestTypeTitle" VARCHAR(100) NOT NULL,
    "TestTypeDescription" VARCHAR(500) NULL,
    "TestTypeFees" DECIMAL(12, 4) NOT NULL
);
ALTER TABLE "TestTypes" ADD PRIMARY KEY ("TestTypeID");

CREATE TABLE "TestAppointments"(
    "TestAppointmentID" SERIAL NOT NULL,
    "TestTypeID" INTEGER NOT NULL,
    "LocalDrivingLicenseApplicationID" INTEGER NOT NULL,
    "AppointmentDate" TIMESTAMP(0) WITHOUT TIME ZONE NOT NULL,
    "PaidFees" DECIMAL(12, 4) NOT NULL,
    "CreatedByUserID" INTEGER NOT NULL,
    "IsLocked" BOOLEAN NOT NULL,
    "RetakeTestApplicationID" INTEGER NULL
);
ALTER TABLE "TestAppointments" ADD PRIMARY KEY ("TestAppointmentID");

CREATE TABLE "Tests"(
    "TestID" SERIAL NOT NULL,
    "TestAppointmentID" INTEGER NOT NULL,
    "TestResult" BOOLEAN NOT NULL,
    "Notes" VARCHAR(500) NULL,
    "CreatedByUserID" INTEGER NOT NULL
);
ALTER TABLE "Tests" ADD PRIMARY KEY ("TestID");

CREATE TABLE "Licenses"(
    "LicenseID" SERIAL NOT NULL,
    "ApplicationID" INTEGER NOT NULL,
    "DriverID" INTEGER NOT NULL,
    "LicenseClass" INTEGER NOT NULL,
    "IssueDate" TIMESTAMP(0) WITHOUT TIME ZONE NOT NULL,
    "ExpirationDate" TIMESTAMP(0) WITHOUT TIME ZONE NOT NULL,
    "Notes" VARCHAR(500) NULL,
    "PaidFees" DECIMAL(12, 4) NOT NULL,
    "IsActive" BOOLEAN NOT NULL DEFAULT TRUE,
    "IssueReason" SMALLINT NOT NULL,
    "CreatedByUserID" INTEGER NOT NULL
);
ALTER TABLE "Licenses" ADD PRIMARY KEY ("LicenseID");

CREATE TABLE "DetainedLicenses"(
    "DetainID" SERIAL NOT NULL,
    "LicenseID" INTEGER NOT NULL,
    "DetainDate" TIMESTAMP(0) WITHOUT TIME ZONE NOT NULL,
    "FineFees" DECIMAL(12, 4) NOT NULL,
    "CreatedByUserID" INTEGER NOT NULL,
    "IsReleased" BOOLEAN NOT NULL,
    "ReleaseDate" TIMESTAMP(0) WITHOUT TIME ZONE NULL,
    "ReleasedByUserID" INTEGER NULL,
    "ReleaseApplicationID" INTEGER NULL
);
ALTER TABLE "DetainedLicenses" ADD PRIMARY KEY ("DetainID");

ALTER TABLE "Tests"
    ADD CONSTRAINT "tests_createdbyuserid_foreign"
    FOREIGN KEY ("CreatedByUserID") REFERENCES "Users" ("UserID");
ALTER TABLE "TestAppointments"
    ADD CONSTRAINT "testappointments_testtypeid_foreign"
    FOREIGN KEY ("TestTypeID") REFERENCES "TestTypes" ("TestTypeID");
ALTER TABLE "LocalDrivingLicenseApplications"
    ADD CONSTRAINT "localdrivinglicenseapplications_applicationid_foreign"
    FOREIGN KEY ("ApplicationID") REFERENCES "Applications" ("ApplicationID");
ALTER TABLE "Licenses"
    ADD CONSTRAINT "licenses_createdbyuserid_foreign"
    FOREIGN KEY ("CreatedByUserID") REFERENCES "Users" ("UserID");
ALTER TABLE "DetainedLicenses"
    ADD CONSTRAINT "detainedlicenses_releaseapplicationid_foreign"
    FOREIGN KEY ("ReleaseApplicationID") REFERENCES "Applications" ("ApplicationID");
ALTER TABLE "Licenses"
    ADD CONSTRAINT "licenses_driverid_foreign"
    FOREIGN KEY ("DriverID") REFERENCES "Drivers" ("DriverID");
ALTER TABLE "Applications"
    ADD CONSTRAINT "applications_applicantpersonid_foreign"
    FOREIGN KEY ("ApplicantPersonID") REFERENCES "People" ("PersonID");
ALTER TABLE "Tests"
    ADD CONSTRAINT "tests_testappointmentid_foreign"
    FOREIGN KEY ("TestAppointmentID") REFERENCES "TestAppointments" ("TestAppointmentID");
ALTER TABLE "DetainedLicenses"
    ADD CONSTRAINT "detainedlicenses_releasedbyuserid_foreign"
    FOREIGN KEY ("ReleasedByUserID") REFERENCES "Users" ("UserID");
ALTER TABLE "People"
    ADD CONSTRAINT "people_nationalitycountryid_foreign"
    FOREIGN KEY ("NationalityCountryID") REFERENCES "Countries" ("CountryID");
ALTER TABLE "LocalDrivingLicenseApplications"
    ADD CONSTRAINT "localdrivinglicenseapplications_licenseclassid_foreign"
    FOREIGN KEY ("LicenseClassID") REFERENCES "LicenseClasses" ("LicenseClassID");
ALTER TABLE "Licenses"
    ADD CONSTRAINT "licenses_applicationid_foreign"
    FOREIGN KEY ("ApplicationID") REFERENCES "Applications" ("ApplicationID");
ALTER TABLE "Applications"
    ADD CONSTRAINT "applications_createdbyuserid_foreign"
    FOREIGN KEY ("CreatedByUserID") REFERENCES "Users" ("UserID");
ALTER TABLE "Drivers"
    ADD CONSTRAINT "drivers_personid_foreign"
    FOREIGN KEY ("PersonID") REFERENCES "People" ("PersonID");
ALTER TABLE "Licenses"
    ADD CONSTRAINT "licenses_licenseclass_foreign"
    FOREIGN KEY ("LicenseClass") REFERENCES "LicenseClasses" ("LicenseClassID");
ALTER TABLE "DetainedLicenses"
    ADD CONSTRAINT "detainedlicenses_createdbyuserid_foreign"
    FOREIGN KEY ("CreatedByUserID") REFERENCES "Users" ("UserID");
ALTER TABLE "Users"
    ADD CONSTRAINT "users_personid_foreign"
    FOREIGN KEY ("PersonID") REFERENCES "People" ("PersonID");
ALTER TABLE "TestAppointments"
    ADD CONSTRAINT "testappointments_createdbyuserid_foreign"
    FOREIGN KEY ("CreatedByUserID") REFERENCES "Users" ("UserID");
ALTER TABLE "TestAppointments"
    ADD CONSTRAINT "testappointments_localdrivinglicenseapplicationid_foreign"
    FOREIGN KEY ("LocalDrivingLicenseApplicationID")
    REFERENCES "LocalDrivingLicenseApplications" ("LocalDrivingLicenseApplicationID");
ALTER TABLE "TestAppointments"
    ADD CONSTRAINT "testappointments_retaketestapplicationid_foreign"
    FOREIGN KEY ("RetakeTestApplicationID") REFERENCES "Applications" ("ApplicationID");
ALTER TABLE "Drivers"
    ADD CONSTRAINT "drivers_createdbyuserid_foreign"
    FOREIGN KEY ("CreatedByUserID") REFERENCES "Users" ("UserID");
ALTER TABLE "Applications"
    ADD CONSTRAINT "applications_applicationtypeid_foreign"
    FOREIGN KEY ("ApplicationTypeID") REFERENCES "ApplicationTypes" ("ApplicationTypeID");
ALTER TABLE "DetainedLicenses"
    ADD CONSTRAINT "detainedlicenses_licenseid_foreign"
    FOREIGN KEY ("LicenseID") REFERENCES "Licenses" ("LicenseID");

CREATE UNIQUE INDEX IF NOT EXISTS "IX_People_NationalNo" ON "People" ("NationalNo");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_LocalDrivingLicenseApplications_ApplicationID"
    ON "LocalDrivingLicenseApplications" ("ApplicationID");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_Drivers_PersonID" ON "Drivers" ("PersonID");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_Licenses_ApplicationID" ON "Licenses" ("ApplicationID");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_Licenses_DriverID_LicenseClass"
    ON "Licenses" ("DriverID", "LicenseClass") WHERE "IsActive" = TRUE;

ALTER TABLE "Tests" ADD COLUMN IF NOT EXISTS "TestScore" SMALLINT NULL;
ALTER TABLE "DetainedLicenses" ADD COLUMN IF NOT EXISTS "Reason" VARCHAR(500) NULL;
ALTER TABLE "TestTypes" ALTER COLUMN "TestTypeFees" DROP NOT NULL;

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
    ON "DetainedLicenses" ("LicenseID") WHERE "IsReleased" = FALSE;
CREATE UNIQUE INDEX IF NOT EXISTS "IX_InternationalLicenses_DriverID_Active"
    ON "InternationalLicenses" ("DriverID") WHERE "IsActive" = TRUE;
CREATE INDEX IF NOT EXISTS "IX_InternationalLicenses_LicenseID"
    ON "InternationalLicenses" ("LicenseID");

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
    ON "TestAppointments" ("ApplicationID", "TestTypeID") WHERE "IsLocked" = FALSE;
