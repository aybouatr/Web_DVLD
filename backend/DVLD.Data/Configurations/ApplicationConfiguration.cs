using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVLD.Data.Configurations;

public class ApplicationConfiguration : IEntityTypeConfiguration<Application>
{
    public void Configure(EntityTypeBuilder<Application> builder)
    {
        builder.ToTable("Applications");
        builder.HasKey(application => application.Id);

        builder.Property(application => application.Id)
            .HasColumnName("ApplicationID")
            .ValueGeneratedOnAdd();

        builder.Property(application => application.ApplicantPersonId)
            .HasColumnName("ApplicantPersonID");

        builder.Property(application => application.ApplicationTypeId)
            .HasColumnName("ApplicationTypeID");

        builder.Property(application => application.CreatedByUserId)
            .HasColumnName("CreatedByUserID");
        builder.Property(application => application.RelatedApplicationId)
            .HasColumnName("RelatedApplicationID");
        builder.Property(application => application.RelatedLicenseId)
            .HasColumnName("RelatedLicenseID");

        builder.Property(application => application.Status)
            .HasColumnName("ApplicationStatus")
            .HasConversion<short>();

        builder.Property(application => application.ApplicationDate)
            .HasColumnType("timestamp without time zone")
            .HasPrecision(0);

        builder.Property(application => application.LastStatusDate)
            .HasColumnType("timestamp without time zone")
            .HasPrecision(0);

        builder.Property(application => application.PaidFees)
            .HasPrecision(12, 4);

        builder.HasOne(application => application.ApplicantPerson)
            .WithMany()
            .HasForeignKey(application => application.ApplicantPersonId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(application => application.ApplicationType)
            .WithMany()
            .HasForeignKey(application => application.ApplicationTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(application => application.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(application => application.RelatedApplication)
            .WithMany(application => application.RelatedApplications)
            .HasForeignKey(application => application.RelatedApplicationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(application => application.RelatedLicense)
            .WithMany()
            .HasForeignKey(application => application.RelatedLicenseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
