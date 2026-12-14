using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVLD.Data.Configurations;

public class ApplicationTypeConfiguration : IEntityTypeConfiguration<ApplicationType>
{
    public void Configure(EntityTypeBuilder<ApplicationType> builder)
    {
        builder.ToTable("ApplicationTypes");
        builder.HasKey(type => type.Id);

        builder.Property(type => type.Id)
            .HasColumnName("ApplicationTypeID")
            .ValueGeneratedOnAdd();

        builder.Property(type => type.Title)
            .HasColumnName("ApplicationTypeTitle")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(type => type.Fees)
            .HasColumnName("ApplicationFees")
            .HasPrecision(12, 4);
    }
}
