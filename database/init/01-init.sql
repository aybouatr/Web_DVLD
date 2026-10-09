CREATE TABLE "Countries"(
    "CountryID" SERIAL NOT NULL,
    "CountryName" VARCHAR(50) NOT NULL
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
CREATE TABLE "Users"(
    "UserID" SERIAL NOT NULL,
    "PersonID" INTEGER NOT NULL,
    "UserName" VARCHAR(20) NOT NULL,
    "Password" VARCHAR(20) NOT NULL,
    "IsActive" BOOLEAN NOT NULL DEFAULT TRUE
);
ALTER TABLE
    "Users" ADD PRIMARY KEY("UserID");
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

INSERT INTO "People" ("PersonID", "NationalNo", "FirstName", "LastName", "DateOfBirth", "Gendor", "Address", "Phone", "Email", "NationalityCountryID") VALUES
    (1, 'EG-100001', 'Ahmed', 'Hassan', '1990-04-12', 1, '12 Nile Street, Cairo', '+201001112233', 'ahmed.hassan@example.test', 1),
    (2, 'EG-100002', 'Mona', 'Ali', '1988-09-25', 2, '8 Tahrir Street, Giza', '+201002223344', 'mona.ali@example.test', 1),
    (3, 'US-200001', 'James', 'Miller', '1995-01-18', 1, '45 Main Street, Austin', '+15125550101', 'james.miller@example.test', 2),
    (4, 'DE-300001', 'Sofia', 'Schmidt', '1992-07-03', 2, '21 Lindenstrasse, Berlin', '+49305550102', 'sofia.schmidt@example.test', 3),
    (5, 'EG-100003', 'Omar', 'Nabil', '2001-11-30', 1, '7 El-Haram Road, Giza', '+201003334455', 'omar.nabil@example.test', 1)
ON CONFLICT ("PersonID") DO NOTHING;

INSERT INTO "Users" ("UserID", "PersonID", "UserName", "Password", "IsActive") VALUES
    (1, 1, 'admin', 'Admin123!', TRUE),
    (2, 2, 'mona', 'Mona123!', TRUE)
ON CONFLICT ("UserID") DO NOTHING;

INSERT INTO "LicenseClasses" ("LicenseClassID", "ClassName", "ClassDescription", "MinimumAllowedAge", "DefaultValidityLength", "ClassFees") VALUES
    (1, 'Class A', 'Motorcycles', 18, 10, 120.00),
    (2, 'Class B', 'Private cars and light vehicles', 18, 10, 250.00),
    (3, 'Class C', 'Heavy vehicles', 21, 5, 400.00)
ON CONFLICT ("LicenseClassID") DO NOTHING;

INSERT INTO "ApplicationTypes" ("ApplicationTypeID", "ApplicationTypeTitle", "ApplicationFees") VALUES
    (1, 'New Local Driving License', 50.00),
    (2, 'Renew Driving License', 30.00),
    (3, 'Replacement for Lost License', 75.00)
ON CONFLICT ("ApplicationTypeID") DO NOTHING;

INSERT INTO "TestTypes" ("TestTypeID", "TestTypeTitle", "TestTypeDescription", "TestTypeFees") VALUES
    (1, 'Vision Test', 'Basic eyesight check', 25.00),
    (2, 'Written Test', 'Traffic rules and signs', 40.00),
    (3, 'Street Test', 'Practical driving evaluation', 100.00)
ON CONFLICT ("TestTypeID") DO NOTHING;

INSERT INTO "Drivers" ("DriverID", "PersonID", "CreatedByUserID") VALUES
    (1, 1, 1), (2, 3, 1), (3, 4, 2)
ON CONFLICT ("DriverID") DO NOTHING;

INSERT INTO "Applications" ("ApplicationID", "ApplicantPersonID", "ApplicationDate", "ApplicationTypeID", "ApplicationStatus", "LastStatusDate", "PaidFees", "CreatedByUserID") VALUES
    (1, 1, '2025-01-10', 1, 3, '2025-02-01', 50.00, 1),
    (2, 3, '2025-02-15', 1, 2, '2025-02-15', 50.00, 1),
    (3, 4, '2025-03-05', 1, 1, '2025-03-05', 50.00, 2)
ON CONFLICT ("ApplicationID") DO NOTHING;

INSERT INTO "LocalDrivingLicenseApplications" ("LocalDrivingLicenseApplicationID", "ApplicationID", "LicenseClassID") VALUES
    (1, 1, 2), (2, 2, 2), (3, 3, 1)
ON CONFLICT ("LocalDrivingLicenseApplicationID") DO NOTHING;

INSERT INTO "TestAppointments" ("TestAppointmentID", "TestTypeID", "LocalDrivingLicenseApplicationID", "AppointmentDate", "PaidFees", "CreatedByUserID", "IsLocked") VALUES
    (1, 1, 1, '2025-01-15 09:00:00', 25.00, 1, TRUE),
    (2, 2, 1, '2025-01-22 10:00:00', 40.00, 1, TRUE),
    (3, 3, 1, '2025-01-30 11:00:00', 100.00, 1, TRUE),
    (4, 1, 2, '2025-03-20 09:30:00', 25.00, 2, FALSE)
ON CONFLICT ("TestAppointmentID") DO NOTHING;

INSERT INTO "Tests" ("TestID", "TestAppointmentID", "TestResult", "Notes", "CreatedByUserID") VALUES
    (1, 1, TRUE, 'Vision test passed', 1),
    (2, 2, TRUE, 'Written test passed', 1),
    (3, 3, TRUE, 'Practical test passed', 1)
ON CONFLICT ("TestID") DO NOTHING;

INSERT INTO "Licenses" ("LicenseID", "ApplicationID", "DriverID", "LicenseClass", "IssueDate", "ExpirationDate", "Notes", "PaidFees", "IsActive", "IssueReason", "CreatedByUserID") VALUES
    (1, 1, 1, 2, '2025-02-01', '2035-02-01', 'First issue', 250.00, TRUE, 1, 1),
    (2, 2, 2, 2, '2025-03-01', '2035-03-01', 'First issue', 250.00, TRUE, 1, 1)
ON CONFLICT ("LicenseID") DO NOTHING;

INSERT INTO "DetainedLicenses" ("DetainID", "LicenseID", "DetainDate", "FineFees", "CreatedByUserID", "IsReleased") VALUES
    (1, 2, '2025-04-10', 150.00, 1, FALSE)
ON CONFLICT ("DetainID") DO NOTHING;

SELECT setval(pg_get_serial_sequence('"Countries"', 'CountryID'), GREATEST((SELECT MAX("CountryID") FROM "Countries"), 1));
SELECT setval(pg_get_serial_sequence('"People"', 'PersonID'), GREATEST((SELECT MAX("PersonID") FROM "People"), 1));
SELECT setval(pg_get_serial_sequence('"Users"', 'UserID'), GREATEST((SELECT MAX("UserID") FROM "Users"), 1));
SELECT setval(pg_get_serial_sequence('"Drivers"', 'DriverID'), GREATEST((SELECT MAX("DriverID") FROM "Drivers"), 1));