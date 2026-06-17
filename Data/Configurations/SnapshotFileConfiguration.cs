using CodeRoom.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CodeRoom.Data.Configurations
{
    public class SnapshotFileConfiguration : IEntityTypeConfiguration<SnapshotFile>
    {
        public void Configure(EntityTypeBuilder<SnapshotFile> builder)
        {
            builder.Property(sf => sf.Content)
                .HasMaxLength(500000);


            builder.HasOne(sf => sf.Snapshot)
                .WithMany(sf=>sf.SnapshotsFiles)
                .HasForeignKey(sf=>sf.SnapshotId)
                .OnDelete(DeleteBehavior.Cascade);

        }
    }
}
