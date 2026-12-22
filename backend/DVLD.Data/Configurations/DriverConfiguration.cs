using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVLD.Data.Configurations;

public class DriverConfiguration : IEntityTypeConfiguration<Driver>
{
    public void Configure(EntityTypeBuilder<Driver> builder)
    {
        builder.ToTable("Drivers");
        builder.HasKey(driver => driver.Id);

        builder.Property(driver => driver.Id)
            .HasColumnName("DriverID")
            .ValueGeneratedOnAdd();
        builder.Property(driver => driver.PersonId)
            .HasColumnName("PersonID");
        builder.HasIndex(driver => driver.PersonId)
            .IsUnique();
        builder.Property(driver => driver.CreatedByUserId)
            .HasColumnName("CreatedByUserID");
        builder.Property(driver => driver.CreatedDate)
            .HasColumnType("timestamp without time zone")
            .HasPrecision(0);

        builder.HasOne(driver => driver.Person)
            .WithMany()
            .HasForeignKey(driver => driver.PersonId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(driver => driver.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}