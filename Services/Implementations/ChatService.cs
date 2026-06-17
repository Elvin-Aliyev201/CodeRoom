using CodeRoom.Core.Entities;
using CodeRoom.Data.Context;
using CodeRoom.Services.Interfaces;
using CodeRoom.ViewModels.Message;
using Microsoft.EntityFrameworkCore;

namespace CodeRoom.Services.Implementations
{
    public class ChatService : IChatService
    {
        private readonly AppDbContext _context;

        public ChatService(AppDbContext context)
        {
            _context = context;
        }
        public async Task<List<MessageVM>> GetRecentAsync(int projectId, int take = 50, DateTime? beforeDate = null)
        {
          
            var query = _context.Messages
                .AsNoTracking()
                .Include(m => m.SenderUser)
                .Where(m => m.ProjectId == projectId);

         
            if (beforeDate.HasValue)
            {
                query = query.Where(m => m.CreatedAtUtc < beforeDate.Value);
            }

            return await query
                .OrderByDescending(m => m.CreatedAtUtc)
                .Take(take)
                .Select(m => new MessageVM
                {
                    Id = m.Id,
                    ProjectId = m.ProjectId,
                    SenderUserId = m.SenderUserId,
                    SenderName = m.SenderUser != null ? m.SenderUser.UserName : "Silinmiş İstifadəçi",
                    Text = m.Text,
                    CreatedAtUtc = m.CreatedAtUtc
                })
                .OrderBy(m => m.CreatedAtUtc) 
                .ToListAsync();
        }


        public  async  Task<MessageVM> SendAsync(int projectId, string senderUserId, string text)
        {
           
            if (string.IsNullOrWhiteSpace(text))
                throw new ArgumentException("Mesaj boş ola bilməz.");

            text = text.Trim();
            if (text.Length > 2000)
                throw new ArgumentException("Mesaj 2000 simvoldan uzun ola bilməz.");

            bool isMember = await _context.ProjectMembers
                .AnyAsync(pm => pm.ProjectId == projectId && pm.UserId == senderUserId);

            if (!isMember)
                throw new UnauthorizedAccessException("Siz bu layihənin üzvü deyilsiniz!");

           
            var message = new Message
            {
                ProjectId = projectId,
                SenderUserId = senderUserId,
                Text = text,
                CreatedAtUtc = DateTime.UtcNow
            };

            _context.Messages.Add(message);
            await _context.SaveChangesAsync();

         
            var user = await _context.Users.FindAsync(senderUserId);

            return new MessageVM
            {
                Id = message.Id,
                ProjectId = message.ProjectId,
                SenderUserId = message.SenderUserId,
                SenderName = user?.UserName ?? "Silinmiş İstifadəçi",
                Text = message.Text,
                CreatedAtUtc = message.CreatedAtUtc
            };
        }
    }
}
