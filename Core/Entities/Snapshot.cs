namespace CodeRoom.Core.Entities
{
    public class Snapshot
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public Project Project { get; set; }
        public string? CreatedByUserId { get; set; }

        public AppUser? CreatedByUser { get; set; }

        public string Name { get; set; } = "Adsiz Snapshot";
        public DateTime CreatedAtUtc { get; set; }

        public ICollection<SnapshotFile> SnapshotsFiles { get; set; }

    }
}
