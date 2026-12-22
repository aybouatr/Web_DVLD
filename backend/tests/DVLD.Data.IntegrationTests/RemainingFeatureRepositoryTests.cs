using DVLD.Data.Entities;
using DVLD.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DVLD.Data.IntegrationTests;

public class RemainingFeatureRepositoryTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _database;

    public RemainingFeatureRepositoryTests(PostgresFixture database) => _database = database;

    [Fact]
    public async Task Repositories_ReadSeededTypesAndUnconfiguredSettings()
    {
        await using var context = _database.CreateContext();

        var licenseClasses = await new LicenseClassRepository(context).GetAllAsync();
        Assert.Equal(7, licenseClasses.Count);

        var testTypes = await new TestTypeRepository(context).GetAllAsync();
        Assert.Collection(
            testTypes,
            vision => Assert.Equal(10m, vision.Fees),
            theory => Assert.Equal(20m, theory.Fees),
            practical => Assert.Null(practical.Fees));

        Assert.Empty(await new TestAppointmentRepository(context)
            .GetAllAsync(null, null, null, null));
        Assert.Empty(await new TestRepository(context).GetAllAsync(null, null, null, null));
        Assert.Empty(await new DetentionRepository(context).GetAllAsync(null, null));
        Assert.Empty(await new InternationalLicenseRepository(context).GetAllAsync(null, null));
        Assert.Null((await context.InternationalLicenseSettings.SingleAsync()).ValidityYears);
    }

}

public class RemainingFeatureConfigurationRepositoryTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _database;

    public RemainingFeatureConfigurationRepositoryTests(PostgresFixture database) => _database = database;

    [Fact]
    public async Task PracticalFeesAndInternationalValidity_ArePersistedWithoutDefaults()
    {
        await using var context = _database.CreateContext();
        var setting = await context.InternationalLicenseSettings.SingleAsync();
        setting.ValidityYears = 3;
        context.TestTypeClassFees.Add(new TestTypeClassFee
        {
            TestTypeId = 3,
            LicenseClassId = 3,
            Fees = 42m
        });
        await context.SaveChangesAsync();

        Assert.Equal(3, (await context.InternationalLicenseSettings.SingleAsync()).ValidityYears);
        Assert.Equal(42m, (await context.TestTypeClassFees.SingleAsync()).Fees);
    }
}
