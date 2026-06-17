using CodeRoom.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CodeRoom.Data.Configurations
{
    public class RoomConfiguration : IEntityTypeConfiguration<Room>
    {
        public void Configure(EntityTypeBuilder<Room> builder)
        {
            builder.HasKey(r => r.Id);

            builder.Property(r=>r.Name)
                .IsRequired()
                .HasMaxLength(100);

            builder.HasOne(r => r.Project)
                .WithMany(r => r.Rooms)
                .HasForeignKey(r => r.ProjectId)
                .OnDelete(DeleteBehavior.Cascade); 

        }
    }
}
