namespace CodeRoom.ViewModels.Snapshot
{
    public class SnapshotListVM
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string CreatedByUserName { get; set; } = "Sistem";
        public DateTime CreatedAtUtc { get; set; }
    }
}
