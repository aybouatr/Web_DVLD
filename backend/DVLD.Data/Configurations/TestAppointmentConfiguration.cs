using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVLD.Data.Configurations;

public class TestAppointmentConfiguration : IEntityTypeConfiguration<TestAppointment>
{
    public void Configure(EntityTypeBuilder<TestAppointment> builder)
    {
        builder.ToTable("TestAppointments");
        builder.HasKey(appointment => appointment.Id);
        builder.Property(appointment => appointment.Id)
            .HasColumnName("TestAppointmentID")
            .ValueGeneratedOnAdd();
        builder.Property(appointment => appointment.TestTypeId)
            .HasColumnName("TestTypeID");
        builder.Property(appointment => appointment.ApplicationId)
            .HasColumnName("ApplicationID");
        builder.Property(appointment => appointment.LocalDrivingLicenseApplicationId)
            .HasColumnName("LocalDrivingLicenseApplicationID");
        builder.Property(appointment => appointment.AppointmentDate)
            .HasColumnType("timestamp without time zone")
            .HasPrecision(0);
        builder.Property(appointment => appointment.PaidFees)
            .HasPrecision(12, 4);
        builder.Property(appointment => appointment.CreatedByUserId)
            .HasColumnName("CreatedByUserID");
        builder.Property(appointment => appointment.RetakeTestApplicationId)
            .HasColumnName("RetakeTestApplicationID");

        builder.HasOne(appointment => appointment.TestType)
            .WithMany()
            .HasForeignKey(appointment => appointment.TestTypeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(appointment => appointment.LocalDrivingLicenseApplication)
            .WithMany()
            .HasForeignKey(appointment => appointment.LocalDrivingLicenseApplicationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(appointment => appointment.Application)
            .WithMany()
            .HasForeignKey(appointment => appointment.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(appointment => appointment.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(appointment => appointment.RetakeTestApplication)
            .WithMany()
            .HasForeignKey(appointment => appointment.RetakeTestApplicationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(appointment => new
            {
                appointment.ApplicationId,
                appointment.TestTypeId
            })
            .IsUnique()
            .HasDatabaseName("IX_TestAppointments_Application_TestType_Pending")
            .HasFilter("\"IsLocked\" = FALSE");
    }
}