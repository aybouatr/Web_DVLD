using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVLD.Data.Configurations;

public class ActivityLogConfiguration : IEntityTypeConfiguration<ActivityLog>
{
    public void Configure(EntityTypeBuilder<ActivityLog> builder)
    {
        builder.ToTable("ActivityLogs");
        builder.HasKey(log => log.Id);
        builder.Property(log => log.Id).HasColumnName("ActivityLogID").ValueGeneratedOnAdd();
        // Retain the historical actor ID even if their account is later deleted.
        builder.Property(log => log.UserId).HasColumnName("UserID");
        builder.Property(log => log.Action).HasMaxLength(100).IsRequired();
        builder.Property(log => log.RecordId).HasColumnName("RecordID");
        builder.Property(log => log.OccurredAt).HasColumnType("timestamp with time zone");
    }
}
