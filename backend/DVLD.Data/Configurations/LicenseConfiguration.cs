using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVLD.Data.Configurations;

public class LicenseConfiguration : IEntityTypeConfiguration<License>
{
    public void Configure(EntityTypeBuilder<License> builder)
    {
        builder.ToTable("Licenses");
        builder.HasKey(license => license.Id);

        builder.Property(license => license.Id)
            .HasColumnName("LicenseID")
            .ValueGeneratedOnAdd();
        builder.Property(license => license.ApplicationId)
            .HasColumnName("ApplicationID");
        builder.HasIndex(license => license.ApplicationId)
            .IsUnique();
        builder.HasIndex(license => new { license.DriverId, license.LicenseClassId })
            .IsUnique()
            .HasFilter("\"IsActive\" = TRUE");
        builder.Property(license => license.DriverId)
            .HasColumnName("DriverID");
        builder.Property(license => license.LicenseClassId)
            .HasColumnName("LicenseClass");
        builder.Property(license => license.IssueDate)
            .HasColumnType("timestamp without time zone")
            .HasPrecision(0);
        builder.Property(license => license.ExpirationDate)
            .HasColumnType("timestamp without time zone")
            .HasPrecision(0);
        builder.Property(license => license.Notes)
            .HasMaxLength(500);
        builder.Property(license => license.PaidFees)
            .HasPrecision(12, 4);
        builder.Property(license => license.IsActive)
            .HasDefaultValue(true);
        builder.Property(license => license.IssueReason)
            .HasConversion<short>();
        builder.Property(license => license.CreatedByUserId)
            .HasColumnName("CreatedByUserID");

        builder.HasOne(license => license.Application)
            .WithMany()
            .HasForeignKey(license => license.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(license => license.Driver)
            .WithMany(driver => driver.Licenses)
            .HasForeignKey(license => license.DriverId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(license => license.LicenseClass)
            .WithMany()
            .HasForeignKey(license => license.LicenseClassId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(license => license.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}