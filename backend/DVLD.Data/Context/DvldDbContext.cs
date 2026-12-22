using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace DVLD.Data.Context; 

public class DvldDbContext : DbContext
{
    public DvldDbContext(DbContextOptions<DvldDbContext> options)
        : base(options)
    {
        
    }

    public DbSet<Person> People => Set<Person>();

    public DbSet<PersonDocument> PersonDocuments => Set<PersonDocument>();
    
    public DbSet<Country> Countries => Set<Country>();

    public DbSet<User> Users => Set<User>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Application> Applications => Set<Application>();

    public DbSet<ApplicationType> ApplicationTypes => Set<ApplicationType>();

    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();

    public DbSet<LocalDrivingLicenseApplication> LocalDrivingLicenseApplications =>
        Set<LocalDrivingLicenseApplication>();

    public DbSet<LicenseClass> LicenseClasses => Set<LicenseClass>();

    public DbSet<Driver> Drivers => Set<Driver>();

    public DbSet<License> Licenses => Set<License>();

    public DbSet<TestType> TestTypes => Set<TestType>();

    public DbSet<TestAppointment> TestAppointments => Set<TestAppointment>();

    public DbSet<Test> Tests => Set<Test>();

    public DbSet<TestTypeClassFee> TestTypeClassFees => Set<TestTypeClassFee>();

    public DbSet<DetainedLicense> DetainedLicenses => Set<DetainedLicense>();

    public DbSet<InternationalLicense> InternationalLicenses => Set<InternationalLicense>();

    public DbSet<InternationalLicenseSetting> InternationalLicenseSettings =>
        Set<InternationalLicenseSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder); 

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DvldDbContext).Assembly);
    }
}
