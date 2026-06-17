using CodeRoom.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CodeRoom.Data.Configurations
{
    public class FileEntryConfiguration : IEntityTypeConfiguration<FileEntry>
    {
        public void Configure(EntityTypeBuilder<FileEntry> builder)
        {
            builder.HasKey(x => x.Id);

            builder.Property(x => x.Name).IsRequired().HasMaxLength(100);

            builder.Property(x=>x.Language).IsRequired().HasMaxLength(20);

            builder.Property(x => x.Content)
           .IsRequired();


            builder.HasIndex(x => new { x.ProjectId, x.Name }).IsUnique();

            builder.HasOne(x=>x.Project)
                .WithMany(p=>p.Files)
                .HasForeignKey(x => x.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
