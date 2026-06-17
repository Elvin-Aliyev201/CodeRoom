using CodeRoom.Core.Entities;
using CodeRoom.Core.Enums;
using CodeRoom.Data.Context;
using CodeRoom.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CodeRoom.Services.Implementations
{
    public class MemberService : IMemberService
    {
        private readonly AppDbContext _context;
        private readonly UserManager<AppUser> _userManager;

        public MemberService(AppDbContext context, UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }
        public async Task<(bool Success, string Message)> AddMemberAsync(int projectId, string targetUserQuery)
        {
            var q = (targetUserQuery ?? "").Trim();
            if (string.IsNullOrWhiteSpace(q)) return (false, "İstifadəçi adı və ya email daxil edilməyib.");

            AppUser? targetUser = q.Contains("@")
                ? await _userManager.FindByEmailAsync(q)
                : await _userManager.FindByNameAsync(q);

            if (targetUser == null) return (false, "Belə bir istifadəçi tapılmadı!");

            bool alreadyMember = await _context.ProjectMembers
                .AsNoTracking()
                .AnyAsync(pm => pm.ProjectId == projectId && pm.UserId == targetUser.Id);

            if (alreadyMember) return (false, "Bu istifadəçi artıq layihənin üzvüdür!");

            _context.ProjectMembers.Add(new ProjectMember
            {
                ProjectId = projectId,
                UserId = targetUser.Id,
                Role = ProjectRole.Viewer,
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            return (true, $"{targetUser.UserName} layihəyə əlavə edildi!");
        }

        public async Task<(bool Success, string Message)> ChangeRoleAsync(int projectId, int memberId, ProjectRole newRole)
        {
            var target = await _context.ProjectMembers
                 .FirstOrDefaultAsync(pm => pm.Id == memberId && pm.ProjectId == projectId);

            if (target == null) return (false, "Üzv tapılmadı.");

            if (target.Role == ProjectRole.Owner && newRole != ProjectRole.Owner)
            {
                int ownerCount = await _context.ProjectMembers
                    .AsNoTracking()
                    .CountAsync(pm => pm.ProjectId == projectId && pm.Role == ProjectRole.Owner);

                if (ownerCount <= 1) return (false, "Layihədə ən azı 1 Owner qalmalıdır!");
            }

            target.Role = newRole;
            await _context.SaveChangesAsync();
            return (true, "İstifadəçinin rolu yeniləndi!");
        }

        public async Task<(bool Success, string Message)> RemoveMemberAsync(int projectId, int memberId, string currentUserId)
        {
            var target = await _context.ProjectMembers
                 .FirstOrDefaultAsync(pm => pm.Id == memberId && pm.ProjectId == projectId);

            if (target == null) return (false, "Üzv tapılmadı.");
            if (target.UserId == currentUserId) return (false, "Özünüzü silə bilməzsiniz (Layihəni silin və ya tərk edin).");

            if (target.Role == ProjectRole.Owner)
            {
                int ownerCount = await _context.ProjectMembers
                    .AsNoTracking()
                    .CountAsync(pm => pm.ProjectId == projectId && pm.Role == ProjectRole.Owner);

                if (ownerCount <= 1) return (false, "Yeganə Owner-i silmək olmaz!");
            }

            _context.ProjectMembers.Remove(target);
            await _context.SaveChangesAsync();
            return (true, "İstifadəçi layihədən çıxarıldı!");
        }
    }
}
