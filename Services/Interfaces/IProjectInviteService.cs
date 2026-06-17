using CodeRoom.Core.Entities;
using CodeRoom.Core.Enums;

namespace CodeRoom.Services.Interfaces
{
   
        public enum InviteValidationResult { Valid, NotFound, Expired, AlreadyUsed, AlreadyMember }
        public interface IProjectInviteService
        {
            Task<Guid> GenerateInviteAsync(int projectId, string currentUserId, ProjectRole role);
            Task<InviteValidationResult> ValidateInviteAsync(Guid token, string userId);
        
            Task<(bool Success, int? ProjectId)> AcceptInviteAsync(Guid token, string userId);
            Task<ProjectInvite?> GetInviteByTokenAsync(Guid token);
        }
    
}
