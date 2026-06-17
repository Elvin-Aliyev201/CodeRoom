using CodeRoom.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CodeRoom.Data.Configurations
{
    public class ActivityLogConfiguration : IEntityTypeConfiguration<ActivityLog>
    {
        public void Configure(EntityTypeBuilder<ActivityLog> builder)
        {
            builder.HasOne(al => al.Project)
                .WithMany()
                .HasForeignKey(al => al.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
