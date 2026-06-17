using CodeRoom.Core.Entities;
using CodeRoom.Core.Enums;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion.Internal;

namespace CodeRoom.Services.Interfaces
{
    public interface IWorkspaceService
    {
        Task EnsureDefaultFilesAsync(int projectId);
        Task<List<FileEntry>> GetProjectFilesAsync(int projectId);
        Task<FileEntry?> GetFileByIdAsync(int fileId, int projectId);

        Task<(FileOperationResult Status, FileEntry? File)> AddFileAsync(int projectId, string fileName);
        Task<FileOperationResult> RenameFileAsync(int projectId, int fileId, string newName);
        Task<FileOperationResult> DeleteFileAsync(int projectId, int fileId);

        Task<FileOperationResult> SaveFileContentAsync(int projectId,int fileId,string content);

    }
}
