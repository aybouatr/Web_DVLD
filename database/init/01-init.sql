CREATE TABLE "Countries"(
    "CountryID" SERIAL NOT NULL,
    "CountryName" VARCHAR(50) NOT NULL,
    "Flag"  VARCHAR(150)  
);
ALTER TABLE
    "Countries" ADD PRIMARY KEY("CountryID");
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
ALTER TABLE
    "People" ADD PRIMARY KEY("PersonID");
CREATE TABLE "Users" (
    "UserID" SERIAL PRIMARY KEY,
    "PersonID" INTEGER NOT NULL,
    "UserName" VARCHAR(40) NOT NULL,
    "PasswordHash" VARCHAR(500) NOT NULL,
    "Role" VARCHAR(20) NOT NULL DEFAULT 'Employee',
    "IsActive" BOOLEAN NOT NULL DEFAULT TRUE,

    CONSTRAINT "FK_Users_People_PersonID"
        FOREIGN KEY ("PersonID")
        REFERENCES "People" ("PersonID")
        ON DELETE RESTRICT
);

CREATE UNIQUE INDEX "IX_Users_UserName"
ON "Users" ("UserName");

-- Keep historical actor IDs even after a user account is deleted.
CREATE TABLE "ActivityLogs" (
    "ActivityLogID" SERIAL PRIMARY KEY,
    "UserID" INTEGER NOT NULL,
    "Action" VARCHAR(100) NOT NULL,
    "RecordID" INTEGER NULL,
    "OccurredAt" TIMESTAMPTZ NOT NULL
);

CREATE TABLE "RefreshTokens" (
    id SERIAL PRIMARY KEY,

    user_id INTEGER NOT NULL
        REFERENCES "Users" ("UserID") ON DELETE CASCADE,

    token_hash VARCHAR(64) NOT NULL UNIQUE,
    expires_at TIMESTAMPTZ NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    revoked_at TIMESTAMPTZ NULL
);


CREATE TABLE "Drivers"(
    "DriverID" SERIAL NOT NULL,
    "PersonID" INTEGER NOT NULL,
    "CreatedByUserID" INTEGER NOT NULL,
    "CreatedDate" TIMESTAMP(0) WITHOUT TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP
);
ALTER TABLE
    "Drivers" ADD PRIMARY KEY("DriverID");
CREATE TABLE "LicenseClasses"(
    "LicenseClassID" SERIAL NOT NULL,
    "ClassName" VARCHAR(50) NOT NULL,
    "ClassDescription" VARCHAR(500) NULL,
    "MinimumAllowedAge" SMALLINT NOT NULL,
    "DefaultValidityLength" SMALLINT NOT NULL,
    "ClassFees" DECIMAL(12, 4) NOT NULL
);
ALTER TABLE
    "LicenseClasses" ADD PRIMARY KEY("LicenseClassID");
CREATE TABLE "ApplicationTypes"(
    "ApplicationTypeID" SERIAL NOT NULL,
    "ApplicationTypeTitle" VARCHAR(150) NOT NULL,
    "ApplicationFees" DECIMAL(12, 4) NOT NULL
);
ALTER TABLE
    "ApplicationTypes" ADD PRIMARY KEY("ApplicationTypeID");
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
ALTER TABLE
    "Applications" ADD PRIMARY KEY("ApplicationID");
CREATE TABLE "LocalDrivingLicenseApplications"(
    "LocalDrivingLicenseApplicationID" SERIAL NOT NULL,
    "ApplicationID" INTEGER NOT NULL,
    "LicenseClassID" INTEGER NOT NULL
);
ALTER TABLE
    "LocalDrivingLicenseApplications" ADD PRIMARY KEY(
        "LocalDrivingLicenseApplicationID"
    );
CREATE TABLE "TestTypes"(
    "TestTypeID" SERIAL NOT NULL,
    "TestTypeTitle" VARCHAR(100) NOT NULL,
    "TestTypeDescription" VARCHAR(500) NULL,
    "TestTypeFees" DECIMAL(12, 4) NOT NULL
);
ALTER TABLE
    "TestTypes" ADD PRIMARY KEY("TestTypeID");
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
ALTER TABLE
    "TestAppointments" ADD PRIMARY KEY("TestAppointmentID");
CREATE TABLE "Tests"(
    "TestID" SERIAL NOT NULL,
    "TestAppointmentID" INTEGER NOT NULL,
    "TestResult" BOOLEAN NOT NULL,
    "Notes" VARCHAR(500) NULL,
    "CreatedByUserID" INTEGER NOT NULL
);
ALTER TABLE
    "Tests" ADD PRIMARY KEY("TestID");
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
ALTER TABLE
    "Licenses" ADD PRIMARY KEY("LicenseID");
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
ALTER TABLE
    "DetainedLicenses" ADD PRIMARY KEY("DetainID");
ALTER TABLE
    "Tests" ADD CONSTRAINT "tests_createdbyuserid_foreign" FOREIGN KEY("CreatedByUserID") REFERENCES "Users"("UserID");
ALTER TABLE
    "TestAppointments" ADD CONSTRAINT "testappointments_testtypeid_foreign" FOREIGN KEY("TestTypeID") REFERENCES "TestTypes"("TestTypeID");
ALTER TABLE
    "LocalDrivingLicenseApplications" ADD CONSTRAINT "localdrivinglicenseapplications_applicationid_foreign" FOREIGN KEY("ApplicationID") REFERENCES "Applications"("ApplicationID");
ALTER TABLE
    "Licenses" ADD CONSTRAINT "licenses_createdbyuserid_foreign" FOREIGN KEY("CreatedByUserID") REFERENCES "Users"("UserID");
ALTER TABLE
    "DetainedLicenses" ADD CONSTRAINT "detainedlicenses_releaseapplicationid_foreign" FOREIGN KEY("ReleaseApplicationID") REFERENCES "Applications"("ApplicationID");
ALTER TABLE
    "Licenses" ADD CONSTRAINT "licenses_driverid_foreign" FOREIGN KEY("DriverID") REFERENCES "Drivers"("DriverID");
ALTER TABLE
    "Applications" ADD CONSTRAINT "applications_applicantpersonid_foreign" FOREIGN KEY("ApplicantPersonID") REFERENCES "People"("PersonID");
ALTER TABLE
    "Tests" ADD CONSTRAINT "tests_testappointmentid_foreign" FOREIGN KEY("TestAppointmentID") REFERENCES "TestAppointments"("TestAppointmentID");
ALTER TABLE
    "DetainedLicenses" ADD CONSTRAINT "detainedlicenses_releasedbyuserid_foreign" FOREIGN KEY("ReleasedByUserID") REFERENCES "Users"("UserID");
ALTER TABLE
    "People" ADD CONSTRAINT "people_nationalitycountryid_foreign" FOREIGN KEY("NationalityCountryID") REFERENCES "Countries"("CountryID");
ALTER TABLE
    "LocalDrivingLicenseApplications" ADD CONSTRAINT "localdrivinglicenseapplications_licenseclassid_foreign" FOREIGN KEY("LicenseClassID") REFERENCES "LicenseClasses"("LicenseClassID");
ALTER TABLE
    "Licenses" ADD CONSTRAINT "licenses_applicationid_foreign" FOREIGN KEY("ApplicationID") REFERENCES "Applications"("ApplicationID");
ALTER TABLE
    "Applications" ADD CONSTRAINT "applications_createdbyuserid_foreign" FOREIGN KEY("CreatedByUserID") REFERENCES "Users"("UserID");
ALTER TABLE
    "Drivers" ADD CONSTRAINT "drivers_personid_foreign" FOREIGN KEY("PersonID") REFERENCES "People"("PersonID");
ALTER TABLE
    "Licenses" ADD CONSTRAINT "licenses_licenseclass_foreign" FOREIGN KEY("LicenseClass") REFERENCES "LicenseClasses"("LicenseClassID");
ALTER TABLE
    "DetainedLicenses" ADD CONSTRAINT "detainedlicenses_createdbyuserid_foreign" FOREIGN KEY("CreatedByUserID") REFERENCES "Users"("UserID");
ALTER TABLE
    "Users" ADD CONSTRAINT "users_personid_foreign" FOREIGN KEY("PersonID") REFERENCES "People"("PersonID");
ALTER TABLE
    "TestAppointments" ADD CONSTRAINT "testappointments_createdbyuserid_foreign" FOREIGN KEY("CreatedByUserID") REFERENCES "Users"("UserID");
ALTER TABLE
    "TestAppointments" ADD CONSTRAINT "testappointments_localdrivinglicenseapplicationid_foreign" FOREIGN KEY(
        "LocalDrivingLicenseApplicationID"
    ) REFERENCES "LocalDrivingLicenseApplications"(
        "LocalDrivingLicenseApplicationID"
    );
ALTER TABLE
    "TestAppointments" ADD CONSTRAINT "testappointments_retaketestapplicationid_foreign" FOREIGN KEY("RetakeTestApplicationID") REFERENCES "Applications"("ApplicationID");
ALTER TABLE
    "Drivers" ADD CONSTRAINT "drivers_createdbyuserid_foreign" FOREIGN KEY("CreatedByUserID") REFERENCES "Users"("UserID");
ALTER TABLE
    "Applications" ADD CONSTRAINT "applications_applicationtypeid_foreign" FOREIGN KEY("ApplicationTypeID") REFERENCES "ApplicationTypes"("ApplicationTypeID");
ALTER TABLE
    "DetainedLicenses" ADD CONSTRAINT "detainedlicenses_licenseid_foreign" FOREIGN KEY("LicenseID") REFERENCES "Licenses"("LicenseID");

-- Development seed data. IDs are explicit so the sample relationships are easy to inspect.
INSERT INTO "Countries" ("CountryID", "CountryName") VALUES
    (1, 'Egypt'), (2, 'United States'), (3, 'Germany')
ON CONFLICT ("CountryID") DO NOTHING;

SELECT setval(pg_get_serial_sequence('"Countries"', 'CountryID'), GREATEST((SELECT MAX("CountryID") FROM "Countries"), 1));
SELECT setval(pg_get_serial_sequence('"People"', 'PersonID'), GREATEST((SELECT MAX("PersonID") FROM "People"), 1));
SELECT setval(pg_get_serial_sequence('"Users"', 'UserID'), GREATEST((SELECT MAX("UserID") FROM "Users"), 1));
SELECT setval(pg_get_serial_sequence('"Drivers"', 'DriverID'), GREATEST((SELECT MAX("DriverID") FROM "Drivers"), 1));
