using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVLD.Data.Configurations;

public class CountryConfiguration : IEntityTypeConfiguration<Country>
{
    public void Configure(EntityTypeBuilder<Country> builder)
    {
        builder.ToTable("Countries");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .HasColumnName("CountryID")
            .ValueGeneratedOnAdd();

        builder.Property(c => c.Name)
            .HasColumnName("CountryName")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(c => c.Flag)
            .HasColumnName("Flag")
            .HasMaxLength(10)
            .IsRequired();
    }
}
