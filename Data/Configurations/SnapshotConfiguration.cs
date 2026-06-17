using CodeRoom.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CodeRoom.Data.Configurations
{
    public class SnapshotConfiguration : IEntityTypeConfiguration<Snapshot>
    {
        public void Configure(EntityTypeBuilder<Snapshot> builder)
        {
            builder.Property(s => s.Name)
                 .HasMaxLength(100);


            builder.HasOne(s => s.Project)
                .WithMany()
                .HasForeignKey(s => s.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);


            builder.HasOne(s=>s.CreatedByUser)
                .WithMany()
                .HasForeignKey(s=>s.CreatedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
