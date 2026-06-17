using CodeRoom.Core.Entities;
using CodeRoom.Data.Context;
using CodeRoom.Services.Interfaces;
using CodeRoom.ViewModels.Snapshot;
using Microsoft.EntityFrameworkCore;

namespace CodeRoom.Services.Implementations
{
    public class SnapshotService:ISnapshotService
    {
        private readonly AppDbContext _context;

        public SnapshotService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<int> CreateSnapshotAsync(int projectId, string userId, string snapshotName = "Auto Snapshot")
        {
            var currentFiles = await _context.FileEntries
                .AsNoTracking()
                .Where(sf => sf.ProjectId == projectId)
                .ToListAsync();


            if (!currentFiles.Any())
            {
                throw new Exception("Layihede hec bir fayl yoxdur. Bos Snapshot alina bilmez  ");
            }

            var snapshot = new Snapshot
            {
                ProjectId = projectId,
                CreatedByUserId = userId,
                Name = snapshotName,
                CreatedAtUtc = DateTime.UtcNow,
                SnapshotsFiles = new List<SnapshotFile>()
            };


            foreach(var files in currentFiles)
            {
                snapshot.SnapshotsFiles.Add(new SnapshotFile
                {
                    FileName = files.Name,
                    Language = files.Language ?? "txt",
                    Content = files.Content ?? string.Empty
                });
            }

            _context.Snapshots.Add(snapshot);

            await _context.SaveChangesAsync();

            return snapshot.Id;
                
        }

        public async Task<List<SnapshotListVM>> GetSnapshotsAsync(int projectId)
        {
           return await _context.Snapshots
                .AsNoTracking()
                .Include(s=>s.CreatedByUser)
                .Where(s=>s.ProjectId==projectId)
                .OrderByDescending(s=>s.CreatedAtUtc)
                .Select(s=> new SnapshotListVM
                {
                    Id = s.Id,
                    Name = s.Name,
                    CreatedByUserName = s.CreatedByUser != null ? s.CreatedByUser.UserName : "Silinmiş İstifadəçi",
                    CreatedAtUtc = s.CreatedAtUtc
                })
                .ToListAsync();
        }

        public async Task RevertSnapshotAsync(int projectId, int snapshotId)
        {
            var snapshot = await _context.Snapshots
                .Include(s => s.SnapshotsFiles)
                .FirstOrDefaultAsync(s => s.Id == snapshotId && s.ProjectId == projectId);


            if(snapshot == null)
            {
                throw new Exception("Snapshot tapilmadi ve ya bu layiheye aid deyil");
            }

            var currentFiles= await _context.FileEntries
                .Where(f=>f.ProjectId==projectId)
                .ToListAsync();


            if (currentFiles.Any())
            {
                _context.FileEntries.RemoveRange(currentFiles);
            }

            var restoredFile = new List<FileEntry> ();

            foreach(var snapFile in snapshot.SnapshotsFiles)
            {
                restoredFile.Add(new FileEntry
                {
                    ProjectId = projectId,
                    Name = snapFile.FileName,
                    Language = snapFile.Language,
                    Content = snapFile.Content
                });
            }

            if (restoredFile.Any())
            {
                _context.FileEntries.AddRange(restoredFile);
            }
            await _context.SaveChangesAsync();

        }
    }
}
