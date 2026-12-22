using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVLD.Data.Configurations;

public class TestConfiguration : IEntityTypeConfiguration<Test>
{
    public void Configure(EntityTypeBuilder<Test> builder)
    {
        builder.ToTable("Tests");
        builder.HasKey(test => test.Id);
        builder.Property(test => test.Id)
            .HasColumnName("TestID")
            .ValueGeneratedOnAdd();
        builder.Property(test => test.TestAppointmentId)
            .HasColumnName("TestAppointmentID");
        builder.Property(test => test.Result)
            .HasColumnName("TestResult");
        builder.Property(test => test.Score)
            .HasColumnName("TestScore");
        builder.Property(test => test.Notes)
            .HasMaxLength(500);
        builder.Property(test => test.CreatedByUserId)
            .HasColumnName("CreatedByUserID");

        builder.HasOne(test => test.TestAppointment)
            .WithMany(appointment => appointment.Tests)
            .HasForeignKey(test => test.TestAppointmentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(test => test.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(test => test.TestAppointmentId)
            .IsUnique()
            .HasDatabaseName("IX_Tests_TestAppointmentID");
    }
}