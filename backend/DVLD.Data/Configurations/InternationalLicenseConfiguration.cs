using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVLD.Data.Configurations;

public class InternationalLicenseConfiguration : IEntityTypeConfiguration<InternationalLicense>
{
    public void Configure(EntityTypeBuilder<InternationalLicense> builder)
    {
        builder.ToTable("InternationalLicenses");
        builder.HasKey(internationalLicense => internationalLicense.Id);
        builder.Property(internationalLicense => internationalLicense.Id)
            .HasColumnName("InternationalLicenseID")
            .ValueGeneratedOnAdd();
        builder.Property(internationalLicense => internationalLicense.ApplicationId)
            .HasColumnName("ApplicationID");
        builder.Property(internationalLicense => internationalLicense.DriverId)
            .HasColumnName("DriverID");
        builder.Property(internationalLicense => internationalLicense.LicenseId)
            .HasColumnName("LicenseID");
        builder.Property(internationalLicense => internationalLicense.IssueDate)
            .HasColumnName("IssueDate")
            .HasColumnType("timestamp without time zone")
            .HasPrecision(0);
        builder.Property(internationalLicense => internationalLicense.ExpirationDate)
            .HasColumnName("ExpirationDate")
            .HasColumnType("timestamp without time zone")
            .HasPrecision(0);
        builder.Property(internationalLicense => internationalLicense.IsActive)
            .HasColumnName("IsActive")
            .HasDefaultValue(true);
        builder.Property(internationalLicense => internationalLicense.CreatedByUserId)
            .HasColumnName("CreatedByUserID");

        builder.HasOne(internationalLicense => internationalLicense.Application)
            .WithMany()
            .HasForeignKey(internationalLicense => internationalLicense.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(internationalLicense => internationalLicense.Driver)
            .WithMany()
            .HasForeignKey(internationalLicense => internationalLicense.DriverId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(internationalLicense => internationalLicense.License)
            .WithMany()
            .HasForeignKey(internationalLicense => internationalLicense.LicenseId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(internationalLicense => internationalLicense.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(internationalLicense => internationalLicense.ApplicationId)
            .IsUnique()
            .HasDatabaseName("IX_InternationalLicenses_ApplicationID");
        builder.HasIndex(internationalLicense => internationalLicense.DriverId)
            .IsUnique()
            .HasDatabaseName("IX_InternationalLicenses_DriverID_Active")
            .HasFilter("\"IsActive\" = TRUE");
    }
}