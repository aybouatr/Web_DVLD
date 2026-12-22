using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVLD.Data.Configurations;

public class InternationalLicenseSettingConfiguration
    : IEntityTypeConfiguration<InternationalLicenseSetting>
{
    public void Configure(EntityTypeBuilder<InternationalLicenseSetting> builder)
    {
        builder.ToTable("InternationalLicenseSettings");
        builder.HasKey(setting => setting.Id);
        builder.Property(setting => setting.Id)
            .HasColumnName("SettingID")
            .ValueGeneratedNever();
        builder.Property(setting => setting.ValidityYears)
            .HasColumnName("ValidityYears");
    }
}
