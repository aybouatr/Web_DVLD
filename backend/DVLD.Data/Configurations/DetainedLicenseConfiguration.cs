using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVLD.Data.Configurations;

public class DetainedLicenseConfiguration : IEntityTypeConfiguration<DetainedLicense>
{
    public void Configure(EntityTypeBuilder<DetainedLicense> builder)
    {
        builder.ToTable("DetainedLicenses");
        builder.HasKey(detainedLicense => detainedLicense.Id);
        builder.Property(detainedLicense => detainedLicense.Id)
            .HasColumnName("DetainID")
            .ValueGeneratedOnAdd();
        builder.Property(detainedLicense => detainedLicense.LicenseId)
            .HasColumnName("LicenseID");
        builder.Property(detainedLicense => detainedLicense.DetainDate)
            .HasColumnName("DetainDate")
            .HasColumnType("timestamp without time zone")
            .HasPrecision(0);
        builder.Property(detainedLicense => detainedLicense.FineFees)
            .HasColumnName("FineFees")
            .HasPrecision(12, 4);
        builder.Property(detainedLicense => detainedLicense.Reason)
            .HasColumnName("Reason")
            .HasMaxLength(500);
        builder.Property(detainedLicense => detainedLicense.CreatedByUserId)
            .HasColumnName("CreatedByUserID");
        builder.Property(detainedLicense => detainedLicense.IsReleased)
            .HasColumnName("IsReleased");
        builder.Property(detainedLicense => detainedLicense.ReleaseDate)
            .HasColumnName("ReleaseDate")
            .HasColumnType("timestamp without time zone")
            .HasPrecision(0);
        builder.Property(detainedLicense => detainedLicense.ReleasedByUserId)
            .HasColumnName("ReleasedByUserID");
        builder.Property(detainedLicense => detainedLicense.ReleaseApplicationId)
            .HasColumnName("ReleaseApplicationID");

        builder.HasOne(detainedLicense => detainedLicense.License)
            .WithMany()
            .HasForeignKey(detainedLicense => detainedLicense.LicenseId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(detainedLicense => detainedLicense.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(detainedLicense => detainedLicense.ReleasedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Application>()
            .WithMany()
            .HasForeignKey(detainedLicense => detainedLicense.ReleaseApplicationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(detainedLicense => detainedLicense.LicenseId)
            .IsUnique()
            .HasDatabaseName("IX_DetainedLicenses_LicenseID_Active")
            .HasFilter("\"IsReleased\" = FALSE");
    }
}