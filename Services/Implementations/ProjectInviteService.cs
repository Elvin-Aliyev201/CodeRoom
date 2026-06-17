using CodeRoom.Core.Entities;
using CodeRoom.Core.Enums;
using CodeRoom.Data.Context;
using CodeRoom.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CodeRoom.Services.Implementations
{
    public class ProjectInviteService : IProjectInviteService
    {
        private readonly AppDbContext _context;

        public ProjectInviteService(AppDbContext context)
        {
            _context = context;
        }
        public async Task<(bool Success, int? ProjectId)> AcceptInviteAsync(Guid token, string userId)
        {
            var validationResult = await ValidateInviteAsync(token, userId);
            if (validationResult != InviteValidationResult.Valid)
                return (false, null); 

            var invite = await _context.ProjectInvites.FirstAsync(i => i.Token == token);

            var newMember = new ProjectMember
            {
                ProjectId = invite.ProjectId,
                UserId = userId,
                Role = invite.ProjectRole,
            };

            _context.ProjectMembers.Add(newMember);
            invite.IsUsed = true;

            await _context.SaveChangesAsync();

            return (true, invite.ProjectId); 
        }

        public async Task<Guid> GenerateInviteAsync(int projectId, string currentUserId, ProjectRole role)
        {
            var invite = new ProjectInvite
            {
                ProjectId = projectId,
                CreatedByUserId = currentUserId,
                ProjectRole = role,
                ExpiresAt = DateTime.UtcNow.AddHours(24),
                Token = Guid.NewGuid()
            };

            _context.ProjectInvites.Add(invite);
            await _context.SaveChangesAsync();

            return invite.Token;
        }

        public async Task<ProjectInvite?> GetInviteByTokenAsync(Guid token)
        {
            return await _context.ProjectInvites
                .Include(i => i.Project)
                .FirstOrDefaultAsync(i => i.Token == token);
        }

        public async Task<InviteValidationResult> ValidateInviteAsync(Guid token, string userId)
        {
           ProjectInvite invite = await _context.ProjectInvites
                .FirstOrDefaultAsync(pi=>pi.Token == token);

            if (invite == null) return InviteValidationResult.NotFound;

            if (invite.IsUsed)
                return InviteValidationResult.AlreadyUsed;

            if (invite.ExpiresAt < DateTime.UtcNow) return InviteValidationResult.Expired;


            bool isAlreadyMember = await _context.ProjectMembers.AnyAsync(m => m.ProjectId == invite.ProjectId && m.UserId == userId);

            if (isAlreadyMember) return InviteValidationResult.AlreadyMember;

            return InviteValidationResult.Valid;



        }
    }
}
