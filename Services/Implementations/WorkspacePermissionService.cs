using CodeRoom.Data.Context;
using CodeRoom.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CodeRoom.Services.Implementations
{
    public class WorkspacePermissionService : IWorkspacePermissionService
    {
        private readonly AppDbContext _context;

        public WorkspacePermissionService(AppDbContext context)
        {
            _context = context;
        }
        public async Task<bool> CanEditAsync(int projectId, string userId)
        {
            var project = await _context.Projects.FindAsync(projectId);
            if (project == null) return false;

           
            if (project.OwnerUserId == userId) return true;

            
            return true;
        }
    }
}
