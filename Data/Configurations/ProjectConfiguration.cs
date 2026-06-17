using CodeRoom.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CodeRoom.Data.Configurations
{
    public class ProjectConfiguration : IEntityTypeConfiguration<Project>
    {
        public void Configure(EntityTypeBuilder<Project> builder)
        {
            builder.Property(p=>p.Name)
                .IsRequired()
                .HasMaxLength(60);

            builder.Property(p=>p.Description)
                .HasMaxLength(500);

            builder.Property(p => p.OwnerUserId)
          .IsRequired();

            builder.HasIndex(p => new { p.OwnerUserId, p.Name })
                .IsUnique();

            builder.Property(p => p.IsArchived)
                .HasDefaultValue(false);

            
            builder.Property(p => p.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");

           
            builder.Property(p => p.UpdatedAt)
                .HasDefaultValueSql("GETUTCDATE()");


            builder.HasOne(u => u.OwnerUser)
                .WithMany(u => u.OwnedProjects)
                .HasForeignKey(u => u.OwnerUserId)
                .OnDelete(DeleteBehavior.Restrict);






        }
    }
}
