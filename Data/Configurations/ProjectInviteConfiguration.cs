using CodeRoom.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CodeRoom.Data.Configurations
{
    public class ProjectInviteConfiguration : IEntityTypeConfiguration<ProjectInvite>
    {
        public void Configure(EntityTypeBuilder<ProjectInvite> builder)
        {
            builder.HasKey(x => x.Id);

           
            builder.HasOne(x => x.Project)
                   .WithMany(x => x.Invites)
                   .HasForeignKey(x => x.ProjectId)
                   .OnDelete(DeleteBehavior.Cascade);

            
            builder.HasOne(x => x.CreatedByUser)
                   .WithMany()
                   .HasForeignKey(x => x.CreatedByUserId)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
