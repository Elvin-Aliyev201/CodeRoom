namespace CodeRoom.ViewModels.WorkSpace
{
    public class WorkspaceVM
    {

        public int ProjectId { get; set; }
        public string ProjectName { get; set; } = null!;
        public bool IsReadOnly { get; set; } 

        public List<FileItemVM> Files { get; set; } = new();
        public ActiveFileVM ActiveFile { get; set; } = null!;
    }

    public class FileItemVM
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public bool IsActive { get; set; }
    }

    public class ActiveFileVM
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string Content { get; set; } = string.Empty;
        public string Language { get; set; } = "text";
    }


}
