using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVLD.Data.Configurations;

public class LicenseClassConfiguration : IEntityTypeConfiguration<LicenseClass>
{
    public void Configure(EntityTypeBuilder<LicenseClass> builder)
    {
        builder.ToTable("LicenseClasses");
        builder.HasKey(licenseClass => licenseClass.Id);

        builder.Property(licenseClass => licenseClass.Id)
            .HasColumnName("LicenseClassID")
            .ValueGeneratedOnAdd();
        builder.Property(licenseClass => licenseClass.Name)
            .HasColumnName("ClassName")
            .HasMaxLength(50)
            .IsRequired();
        builder.Property(licenseClass => licenseClass.Description)
            .HasColumnName("ClassDescription")
            .HasMaxLength(500);
        builder.Property(licenseClass => licenseClass.MinimumAllowedAge)
            .HasColumnName("MinimumAllowedAge");
        builder.Property(licenseClass => licenseClass.DefaultValidityLength)
            .HasColumnName("DefaultValidityLength");
        builder.Property(licenseClass => licenseClass.Fees)
            .HasColumnName("ClassFees")
            .HasPrecision(12, 4);
    }
}