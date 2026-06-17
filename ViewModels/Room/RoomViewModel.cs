namespace CodeRoom.ViewModels.Room
{
    public class RoomViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int ProjectId { get; set; }

       
        public string CreatedByUserName { get; set; } = string.Empty;

        public DateTime CreatedAtUtc { get; set; }
        public bool IsActive { get; set; }
    }
}
