-- Development sample for trying the Applications endpoints; preserve existing types.
INSERT INTO "ApplicationTypes" ("ApplicationTypeID", "ApplicationTypeTitle", "ApplicationFees")
VALUES (1, 'New local driving license', 20.0000)
ON CONFLICT ("ApplicationTypeID") DO NOTHING;

SELECT setval(
    pg_get_serial_sequence('"ApplicationTypes"', 'ApplicationTypeID'),
    GREATEST((SELECT MAX("ApplicationTypeID") FROM "ApplicationTypes"), 1)
);
