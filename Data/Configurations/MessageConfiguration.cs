using CodeRoom.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CodeRoom.Data.Configurations
{
    public class MessageConfiguration : IEntityTypeConfiguration<Message>
    {
        public void Configure(EntityTypeBuilder<Message> entity)
        {
            
            entity.Property(m => m.Text).IsRequired().HasMaxLength(2000);
            entity.Property(m => m.CreatedAtUtc).IsRequired();

           
            entity.HasIndex(m => new { m.ProjectId, m.CreatedAtUtc })
                  .HasDatabaseName("IX_Messages_Project_CreatedAt");

           
            entity.HasOne(m => m.Project)
                  .WithMany(p => p.Messages) 
                  .HasForeignKey(m => m.ProjectId)
                  .OnDelete(DeleteBehavior.Cascade);

           
            entity.HasOne(m => m.SenderUser)
                  .WithMany()
                  .HasForeignKey(m => m.SenderUserId)
                  .OnDelete(DeleteBehavior.SetNull); 

        }
    }
}
