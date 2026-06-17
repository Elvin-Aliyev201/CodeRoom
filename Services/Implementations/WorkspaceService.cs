using CodeRoom.Core.Entities;
using CodeRoom.Core.Enums;
using CodeRoom.Core.Extensions;
using CodeRoom.Data.Context;
using CodeRoom.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CodeRoom.Services.Implementations
{
    public class WorkspaceService : IWorkspaceService
    {
        private readonly AppDbContext _context;

        public WorkspaceService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<(FileOperationResult Status, FileEntry? File)> AddFileAsync(int projectId, string filename)
        {
            string fileName = filename.ClearName();
            if (string.IsNullOrWhiteSpace(fileName))
                return (FileOperationResult.InvalidName, null);

            fileName = fileName.Trim();

            bool exists = await _context.FileEntries.AnyAsync(f => f.ProjectId == projectId && f.Name == fileName);

            if (exists) return (FileOperationResult.DuplicateName, null);

            FileEntry newFile = new FileEntry
            {
                ProjectId = projectId,
                Name = fileName,
                Content = "",
                Language=  GetLanguageFromExtension(fileName),
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now,
               
            };

            try
            {
                await _context.FileEntries.AddAsync(newFile);
                await _context.SaveChangesAsync();
                return (FileOperationResult.Success, newFile);
            }
            catch (DbUpdateException)
            {
                return (FileOperationResult.DuplicateName, null);
            }

        }

        public async Task<FileOperationResult> DeleteFileAsync(int projectId, int fileId)
        {
           FileEntry file = await _context.FileEntries.FindAsync(fileId);
            if(file is  null) return FileOperationResult.NotFound;

            if(file.ProjectId!=projectId) return FileOperationResult.ProjectMismatch;

              _context.FileEntries.Remove(file);
            await _context.SaveChangesAsync();
            return FileOperationResult.Success;
        }

        public async Task EnsureDefaultFilesAsync(int projectId)
        {
           bool hasFile = await _context.FileEntries.AnyAsync(e => e.ProjectId == projectId);
            if (hasFile) return;

            List<FileEntry> defaultFiles = new List<FileEntry>()
            {
                new FileEntry { ProjectId = projectId, Name = "index.html", Language = "html", Content = "..." },

               new FileEntry
                {
                    ProjectId = projectId,
                    Name = "style.css",
                    Language = "css",
                    Content = "body {\n  font-family: Arial, sans-serif;\n  padding: 20px;\n  background-color: #f4f4f9;\n}\n\nh1 {\n  color: #333;\n}\n\nbutton {\n  padding: 10px 20px;\n  background-color: #0d6efd;\n  color: white;\n  border: none;\n  border-radius: 5px;\n  cursor: pointer;\n}\n\nbutton:hover {\n  background-color: #0b5ed7;\n}"
                },


               new FileEntry
                {
                    ProjectId = projectId,
                    Name = "app.js",
                    Language = "javascript",
                    Content = "document.getElementById('helloBtn').addEventListener('click', function() {\n  alert('Hello from CodeRoom!');\n  console.log('Button clicked.');\n});"
                }


            };

            await _context.FileEntries.AddRangeAsync(defaultFiles);
            await _context.SaveChangesAsync();
        }

        public async Task<FileEntry?> GetFileByIdAsync(int projectId, int fileId)
        {
            return await _context.FileEntries
                 .AsNoTracking()
                 .FirstOrDefaultAsync(f => f.Id == fileId && f.ProjectId == projectId);
        }

        public async Task<List<FileEntry>> GetProjectFilesAsync(int projectId)
        {
            return await _context.FileEntries
                .AsNoTracking()
                .Where(f => f.ProjectId == projectId)
                .OrderBy(f => f.Name) 
                .ToListAsync();
        }

        public async Task<FileOperationResult> RenameFileAsync(int projectId, int fileId, string newName)
        {
            if (string.IsNullOrWhiteSpace(newName)) return (FileOperationResult.InvalidName);

            FileEntry file = await _context.FileEntries.FindAsync(fileId);

            if (file == null)
            {
                return FileOperationResult.NotFound;
            }

            if(file.ProjectId != projectId)
            {
                return FileOperationResult.ProjectMismatch;
            }

            if(file.Name.ToLowerInvariant() != newName.ToLowerInvariant())
            {
                bool exists = await _context.FileEntries.AnyAsync(f => f.ProjectId == projectId && f.Name == newName);

                if (exists) return FileOperationResult.DuplicateName;
            }

            file.Name = newName;
            file.Language=GetLanguageFromExtension(newName);
            file.UpdatedAt = DateTime.Now;


            try
            {
                await _context.SaveChangesAsync();
                return FileOperationResult.Success;
            }
            catch (DbUpdateException)
            {
                return FileOperationResult.DuplicateName;
            }
        }



        private static string GetLanguageFromExtension(string fileName)
        {
            var ext = System.IO.Path.GetExtension(fileName).ToLowerInvariant();
            return ext switch
            {
                ".js" => "javascript",
                ".css" => "css",
                ".html" => "html",
                ".json" => "json",
                ".cs" => "csharp",
                _ => "text"
            };
        }

        public async Task<FileOperationResult> SaveFileContentAsync(int projectId, int fileId, string content)
        {
          var file = await _context.FileEntries.FindAsync(fileId);

            if (file == null) return FileOperationResult.NotFound;

            if(file.ProjectId!=projectId) 
                return FileOperationResult.ProjectMismatch;

            file.Content = content?? string.Empty;

            file.UpdatedAt= DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return FileOperationResult.Success;




        }
    }
}
