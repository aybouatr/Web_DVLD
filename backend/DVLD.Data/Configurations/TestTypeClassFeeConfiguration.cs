using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVLD.Data.Configurations;

public class TestTypeClassFeeConfiguration : IEntityTypeConfiguration<TestTypeClassFee>
{
    public void Configure(EntityTypeBuilder<TestTypeClassFee> builder)
    {
        builder.ToTable("TestTypeClassFees");
        builder.HasKey(fee => new { fee.TestTypeId, fee.LicenseClassId });
        builder.Property(fee => fee.TestTypeId).HasColumnName("TestTypeID");
        builder.Property(fee => fee.LicenseClassId).HasColumnName("LicenseClassID");
        builder.Property(fee => fee.Fees)
            .HasColumnName("Fees")
            .HasPrecision(12, 4);

        builder.HasOne<TestType>()
            .WithMany()
            .HasForeignKey(fee => fee.TestTypeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LicenseClass>()
            .WithMany()
            .HasForeignKey(fee => fee.LicenseClassId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
