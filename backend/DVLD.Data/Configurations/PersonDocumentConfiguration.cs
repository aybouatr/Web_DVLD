using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DVLD.Data.Configurations;

public class PersonDocumentConfiguration : IEntityTypeConfiguration<PersonDocument>
{
    public void Configure(EntityTypeBuilder<PersonDocument> builder)
    {
        builder.ToTable("PersonDocuments");
        builder.HasKey(document => document.Id);
        builder.Property(document => document.Id)
            .HasColumnName("PersonDocumentID")
            .ValueGeneratedOnAdd();
        builder.Property(document => document.PersonId)
            .HasColumnName("PersonID");
        builder.Property(document => document.DocumentType)
            .HasConversion<short>();
        builder.Property(document => document.DocumentReference)
            .HasMaxLength(250)
            .IsRequired();
        builder.Property(document => document.ReviewStatus)
            .HasConversion<short>();
        builder.Property(document => document.ReviewNotes)
            .HasMaxLength(500);
        builder.Property(document => document.SubmittedAt)
            .HasColumnType("timestamp with time zone")
            .HasPrecision(0);
        builder.Property(document => document.SubmittedByUserId)
            .HasColumnName("SubmittedByUserID");
        builder.Property(document => document.ReviewedAt)
            .HasColumnType("timestamp with time zone")
            .HasPrecision(0);
        builder.Property(document => document.ReviewedByUserId)
            .HasColumnName("ReviewedByUserID");

        builder.HasOne(document => document.Person)
            .WithMany(person => person.Documents)
            .HasForeignKey(document => document.PersonId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(document => document.SubmittedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(document => document.ReviewedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(document => new
        {
            document.PersonId,
            document.DocumentType,
            document.ReviewStatus
        });
    }
}
