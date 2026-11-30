using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace DVLD.Data.Configurations;

// CREATE TABLE "Users"(
//     "UserID" SERIAL NOT NULL,
//     "PersonID" INTEGER NOT NULL,
//     "UserName" VARCHAR(20) NOT NULL,
//     "Password" VARCHAR(20) NOT NULL,
//     "IsActive" BOOLEAN NOT NULL DEFAULT TRUE
// );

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
    }
}
