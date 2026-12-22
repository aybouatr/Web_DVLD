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

SELECT setval(
    pg_get_serial_sequence('"LicenseClasses"', 'LicenseClassID'),
    GREATEST((SELECT MAX("LicenseClassID") FROM "LicenseClasses"), 1)
);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_LocalDrivingLicenseApplications_ApplicationID"
    ON "LocalDrivingLicenseApplications" ("ApplicationID");
