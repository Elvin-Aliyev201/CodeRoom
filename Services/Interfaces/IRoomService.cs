using CodeRoom.ViewModels.Room;

namespace CodeRoom.Services.Interfaces
{
    public interface IRoomService
    {
       
        Task<RoomViewModel> CreateRoomAsync(int projectId, string name, string userId);

       
        Task<List<RoomViewModel>> GetActiveRoomsByProjectAsync(int projectId);

        
        Task<RoomViewModel?> GetRoomAsync(int roomId);
    }
}
