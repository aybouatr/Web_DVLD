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
    
    public DbSet<Country> Countries => Set<Country>();

    public DbSet<User> Users => Set<User>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Application> Applications => Set<Application>();

    public DbSet<ApplicationType> ApplicationTypes => Set<ApplicationType>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder); 

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DvldDbContext).Assembly);
    }
}
