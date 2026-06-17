using CodeRoom.Core.Entities;
using CodeRoom.Data.Configurations;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CodeRoom.Data.Context
{
    public class AppDbContext:IdentityDbContext<AppUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options):base(options) { }


        public DbSet<Project> Projects { get; set; }
        public DbSet<ProjectMember> ProjectMembers { get; set; }
        public DbSet<ProjectInvite> ProjectInvites { get; set; }

        public DbSet<FileEntry> FileEntries { get; set; }
        public DbSet<Message> Messages { get; set; }

        public DbSet<Snapshot> Snapshots { get; set; }
        public DbSet<SnapshotFile> SnapshotFiles { get; set; }

        public DbSet<Room> Rooms { get; set; }

        public DbSet<ActivityLog> ActivityLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
            
        }



    }
}
