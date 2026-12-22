using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVLD.Data.Configurations;

public class LocalDrivingLicenseApplicationConfiguration
    : IEntityTypeConfiguration<LocalDrivingLicenseApplication>
{
    public void Configure(EntityTypeBuilder<LocalDrivingLicenseApplication> builder)
    {
        builder.ToTable("LocalDrivingLicenseApplications");
        builder.HasKey(application => application.Id);

        builder.Property(application => application.Id)
            .HasColumnName("LocalDrivingLicenseApplicationID")
            .ValueGeneratedOnAdd();

        builder.Property(application => application.ApplicationId)
            .HasColumnName("ApplicationID");

        builder.Property(application => application.LicenseClassId)
            .HasColumnName("LicenseClassID");

        builder.HasIndex(application => application.ApplicationId)
            .IsUnique();

        builder.HasOne(application => application.Application)
            .WithOne(application => application.LocalDrivingLicenseApplication)
            .HasForeignKey<LocalDrivingLicenseApplication>(application => application.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(application => application.LicenseClass)
            .WithMany()
            .HasForeignKey(application => application.LicenseClassId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}