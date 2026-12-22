using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVLD.Data.Configurations;

public class TestTypeConfiguration : IEntityTypeConfiguration<TestType>
{
    public void Configure(EntityTypeBuilder<TestType> builder)
    {
        builder.ToTable("TestTypes");
        builder.HasKey(testType => testType.Id);
        builder.Property(testType => testType.Id)
            .HasColumnName("TestTypeID")
            .ValueGeneratedOnAdd();
        builder.Property(testType => testType.Title)
            .HasColumnName("TestTypeTitle")
            .HasMaxLength(100)
            .IsRequired();
        builder.Property(testType => testType.Description)
            .HasColumnName("TestTypeDescription")
            .HasMaxLength(500);
        builder.Property(testType => testType.Fees)
            .HasColumnName("TestTypeFees")
            .HasPrecision(12, 4)
            .IsRequired(false);
    }
}