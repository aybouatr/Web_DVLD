-- Initial reference data for a new DVLD database.
INSERT INTO "Countries" ("CountryID", "CountryName") VALUES
    (1, 'Egypt'), (2, 'United States'), (3, 'Germany')
ON CONFLICT ("CountryID") DO NOTHING;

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

INSERT INTO "LicenseClasses" (
    "LicenseClassID",
    "ClassName",
    "ClassDescription",
    "MinimumAllowedAge",
    "DefaultValidityLength",
    "ClassFees"
)
VALUES
    (1, 'Small motorcycles', 'Small motorcycles', 18, 5, 15.0000),
    (2, 'Large/heavy motorcycles', 'Large and heavy motorcycles', 21, 5, 30.0000),
    (3, 'Regular cars/light vehicles', 'Regular cars and light vehicles', 18, 10, 20.0000),
    (4, 'Commercial cars', 'Commercial cars, including taxi and limousine', 21, 10, 200.0000),
    (5, 'Agricultural vehicles/tractors', 'Agricultural vehicles and tractors', 21, 10, 50.0000),
    (6, 'Small and medium buses', 'Small and medium buses', 21, 10, 250.0000),
    (7, 'Trucks and heavy vehicles', 'Trucks and heavy vehicles', 21, 10, 300.0000)
ON CONFLICT ("LicenseClassID") DO NOTHING;

INSERT INTO "TestTypes" ("TestTypeID", "TestTypeTitle", "TestTypeDescription", "TestTypeFees")
VALUES
    (1, 'Vision Test', 'Vision screening', 10),
    (2, 'Theory Test', 'Traffic law and road safety examination', 20),
    (3, 'Practical Driving Test', 'Practical driving assessment', NULL)
ON CONFLICT ("TestTypeID") DO NOTHING;

INSERT INTO "InternationalLicenseSettings" ("SettingID", "ValidityYears")
VALUES (1, NULL)
ON CONFLICT ("SettingID") DO NOTHING;

SELECT setval(
    pg_get_serial_sequence('"Countries"', 'CountryID'),
    GREATEST((SELECT MAX("CountryID") FROM "Countries"), 1)
);
SELECT setval(
    pg_get_serial_sequence('"ApplicationTypes"', 'ApplicationTypeID'),
    GREATEST((SELECT MAX("ApplicationTypeID") FROM "ApplicationTypes"), 1)
);
SELECT setval(
    pg_get_serial_sequence('"LicenseClasses"', 'LicenseClassID'),
    GREATEST((SELECT MAX("LicenseClassID") FROM "LicenseClasses"), 1)
);
SELECT setval(
    pg_get_serial_sequence('"TestTypes"', 'TestTypeID'),
    GREATEST((SELECT MAX("TestTypeID") FROM "TestTypes"), 1)
);
SELECT setval(pg_get_serial_sequence('"People"', 'PersonID'), 1);
SELECT setval(pg_get_serial_sequence('"Users"', 'UserID'), 1);
SELECT setval(pg_get_serial_sequence('"Drivers"', 'DriverID'), 1);
