using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVLD.Data.Configurations;

public class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        builder.ToTable("People"); 

        builder.HasKey(p => p.Id); 

        builder.Property(p => p.Id)
            .HasColumnName("PersonID")
            .ValueGeneratedOnAdd();

        builder.Property(p => p.NationalNO)
            .HasColumnName("NationalNo")
            .HasMaxLength(20)
            .IsRequired();

        builder.HasIndex(p => p.NationalNO)
            .HasDatabaseName("IX_People_NationalNo")
            .IsUnique();

        builder.Property(p => p.FirstName)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(p => p.SecondName)
            .HasMaxLength(20)
            .HasDefaultValue(string.Empty)
            .IsRequired();

        builder.Property(p => p.ThirdName)
            .HasMaxLength(20)
            .HasDefaultValue(string.Empty)
            .IsRequired();

        builder.Property(p => p.LastName)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(p => p.DateOfBirth)
            .HasColumnType("timestamp without time zone")
            .HasPrecision(0);

        builder.Property(p => p.Address)
            .HasMaxLength(500)
            .IsRequired();

        // The existing database stores male = 1 and female = 2 in "Gendor".
        builder.Property(p => p.Gender)
            .HasColumnName("Gendor")
            .HasConversion(
                value => value ? (short)1 : (short)2,
                value => value == 1);

        builder.Property(p => p.Email)
            .HasMaxLength(50)
            .IsRequired(false);

        builder.Property(p => p.Phone)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(p => p.ImagePath)
            .HasMaxLength(250)
            .IsRequired(false);

        builder.Property(p => p.FK_NationalityCountry)
            .HasColumnName("NationalityCountryID");

        builder.HasOne(p => p.NationalityCountry)
            .WithMany()
            .HasForeignKey(p => p.FK_NationalityCountry)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(person => person.Documents)
            .WithOne(document => document.Person)
            .HasForeignKey(document => document.PersonId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
