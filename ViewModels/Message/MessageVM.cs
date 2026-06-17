namespace CodeRoom.ViewModels.Message
{
    public class MessageVM
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public string? SenderUserId { get; set; }
        public string SenderName { get; set; } = "Silinmiş İstifadəçi";
        public string Text { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }
    }
}
