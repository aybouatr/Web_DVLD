using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVLD.Data.Configurations;

public class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        // Table
        builder.ToTable("People");

        // Primary Key
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id)
            .ValueGeneratedOnAdd();

        // National Number
        builder.Property(p => p.NationalNO)
            .HasMaxLength(50)
            .IsRequired();

        builder.HasIndex(p => p.NationalNO)
            .IsUnique();

        // Names
        builder.Property(p => p.FirstName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(p => p.LastName)
            .HasColumnName("LastName")
            .HasMaxLength(100)
            .IsRequired();

        // Date of Birth
        builder.Property(p => p.DateOfBirth)
            .HasColumnType("date")
            .IsRequired();

        // Address
        builder.Property(p => p.Address)
            .HasMaxLength(500)
            .IsRequired();

        // Gender
        builder.Property(p => p.Gender)
            .IsRequired();

        // Email
        builder.Property(p => p.Email)
            .HasMaxLength(255);

        // Phone
        builder.Property(p => p.Phone)
            .HasMaxLength(30);

        // Profile Image
        builder.Property(p => p.ImagePath)
            .HasMaxLength(500)
            .IsRequired(false);

        // Foreign Key
        builder.Property(p => p.FK_NationalityCountry)
            .IsRequired();

        // Relationship
        // builder.HasOne<Country>()
        //     .WithMany()
        //     .HasForeignKey(p => p.FK_NationalityCountry)
        //     .OnDelete(DeleteBehavior.Restrict);
    }
}