namespace CodeRoom.Core.Entities
{
    public class SnapshotFile
    {
        public int Id { get; set; }

        public Snapshot Snapshot { get; set; }

        public int SnapshotId { get; set; }

        public string FileName { get; set; }
        public string Language { get; set; }

        public string Content { get; set; }


       
    }
}
