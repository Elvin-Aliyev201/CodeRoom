using CodeRoom.Core.Entities;
using CodeRoom.Data.Context;
using CodeRoom.Services.Interfaces;
using CodeRoom.ViewModels.Room;
using Microsoft.EntityFrameworkCore;

namespace CodeRoom.Services.Implementations
{
    public class RoomService : IRoomService
    {
        private readonly AppDbContext _context;

        public RoomService(AppDbContext context)
        {
            _context = context;
        }
        public async Task<RoomViewModel> CreateRoomAsync(int projectId, string name, string userId)
        {
            var room = new Room
            {
                Name = name,
                ProjectId = projectId,
                CreatedByUserId = userId,
                CreatedAtUtc = DateTime.UtcNow,
                IsActive = true,
            };

            _context.Rooms.Add(room);
            await _context.SaveChangesAsync();


            return await GetRoomAsync(room.Id) ?? throw new Exception("Otaq yaradıldı, amma tapılmadı!");
        }

        public async Task<List<RoomViewModel>> GetActiveRoomsByProjectAsync(int projectId)
        {
            return await _context.Rooms
                 .Include(r => r.CreatedByUser) 
                 .Where(r => r.ProjectId == projectId && r.IsActive)
                 .OrderByDescending(r => r.CreatedAtUtc)
                 .Select(r => new RoomViewModel
                 {
                     Id = r.Id,
                     Name = r.Name,
                     ProjectId = r.ProjectId,
                     CreatedByUserName = r.CreatedByUser != null ? r.CreatedByUser.UserName : "Bilinməyən",
                     CreatedAtUtc = r.CreatedAtUtc,
                     IsActive = r.IsActive
                 })
                 .ToListAsync();
        }

        public async  Task<RoomViewModel?> GetRoomAsync(int roomId)
        {
            var room = await _context.Rooms
                 .Include(r => r.CreatedByUser)
                 .FirstOrDefaultAsync(r => r.Id == roomId);

            if (room == null) return null;

            return new RoomViewModel
            {
                Id = room.Id,
                Name = room.Name,
                ProjectId = room.ProjectId,
                CreatedByUserName = room.CreatedByUser != null ? room.CreatedByUser.UserName : "Bilinməyən",
                CreatedAtUtc = room.CreatedAtUtc,
                IsActive = room.IsActive
            };
        }
    }
}
