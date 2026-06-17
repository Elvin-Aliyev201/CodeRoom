using CodeRoom.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CodeRoom.Data.Configurations
{
    public class ProjectMemberConfiguration : IEntityTypeConfiguration<ProjectMember>
    {
        public void Configure(EntityTypeBuilder<ProjectMember> builder)
        {
            builder.HasIndex(pm => new { pm.UserId, pm.ProjectId })
                 .IsUnique();

            builder.HasOne(pm=>pm.Project)
                .WithMany(pm=>pm.Members)
                .HasForeignKey(pm=>pm.ProjectId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.HasOne(pm=>pm.User)
                .WithMany(pm=>pm.ProjectMemberships)
                .HasForeignKey(pm=>pm.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Property(pm => pm.Role)
                .HasConversion<int>();


        }
    }
}
