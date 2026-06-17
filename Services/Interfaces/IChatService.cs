using CodeRoom.ViewModels.Message;

namespace CodeRoom.Services.Interfaces
{
    public interface IChatService
    {
        
        Task<MessageVM> SendAsync(int projectId, string senderUserId, string text);


        Task<List<MessageVM>> GetRecentAsync(int projectId, int take = 50, DateTime? beforeDate = null);
    }
}
