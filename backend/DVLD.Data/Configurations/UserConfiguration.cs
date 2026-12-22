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
            .HasDatabaseName("IX_Users_UserName")
            .IsUnique();

        builder.HasIndex(u => u.PersonId)
            .HasDatabaseName("IX_Users_PersonID")
            .IsUnique();

        builder.Property(u => u.PasswordHash)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(u => u.Role)
            .HasMaxLength(20)
            .HasDefaultValue("Employee")
            .IsRequired();

        builder.HasOne(u => u.Person)
            .WithOne(p => p.User)
            .HasForeignKey<User>(u => u.PersonId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
