using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace DVLD.Data.Configurations;


public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users"); 

        builder.HasKey(u => u.Id); 

        builder.Property(u => u.Id)
            .HasColumnName("UserID")
            .ValueGeneratedOnAdd();

        builder.Property(u => u.UserName)
            .HasMaxLength(40)
            .IsRequired();
        builder.Property(u => u.PersonId)
            .HasColumnName("PersonID")
            .IsRequired();

        builder.HasIndex(u => u.UserName)
            .HasDatabaseName("UserName")
            .IsUnique();

        builder.Property(u => u.PasswordHash)
            .HasMaxLength(500)
            .IsRequired();

        builder.HasOne(u => u.Person)
            .WithOne()
            .HasForeignKey<User>(u => u.PersonId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
