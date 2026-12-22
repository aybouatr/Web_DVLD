CREATE UNIQUE INDEX IF NOT EXISTS "IX_Drivers_PersonID"
    ON "Drivers" ("PersonID");

CREATE UNIQUE INDEX IF NOT EXISTS "IX_Licenses_ApplicationID"
    ON "Licenses" ("ApplicationID");

CREATE UNIQUE INDEX IF NOT EXISTS "IX_Licenses_DriverID_LicenseClass"
    ON "Licenses" ("DriverID", "LicenseClass")
    WHERE "IsActive" = TRUE;
