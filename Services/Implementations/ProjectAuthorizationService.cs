using CodeRoom.Core.Enums;
using CodeRoom.Data.Context;
using CodeRoom.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CodeRoom.Services.Implementations
{
    public class ProjectAuthorizationService : IProjectAuthorizationService
    {
        private readonly AppDbContext _context;

        public ProjectAuthorizationService(AppDbContext context)
        {
            _context = context;
        }
        public async Task<ProjectRole?> GetRoleAsync(int projectId, string userId)
        {
            return await _context.ProjectMembers
               .AsNoTracking()
               .Where(pm => pm.ProjectId == projectId && pm.UserId == userId)
               .Select(pm => (ProjectRole?)pm.Role)
               .FirstOrDefaultAsync();
        }

        public async Task<bool> IsMemberAsync(int projectId, string userId)
        {
            return await _context.ProjectMembers
                .AsNoTracking()
                .AnyAsync(pm => pm.ProjectId == projectId && pm.UserId == userId);
        }

        public Task<bool> OwnerOnlyAsync(int projectId, string userId)
            => RequireRoleAsync(projectId, userId, ProjectRole.Owner);

        public async Task<bool> RequireRoleAsync(int projectId, string userId, ProjectRole minRole)
        {
            var role = await GetRoleAsync(projectId, userId);
            if (role == null) return false;

            return role.Value <= minRole;
        }
    }
}
