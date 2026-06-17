using CodeRoom.Core.Enums;

namespace CodeRoom.ViewModels.Project
{
    public class ProjectMembersVM
    {
        public int ProjectId { get; set; }
        public string ProjectName { get; set; } = "";

        public bool IsOwner { get; set; }

        public List<MemberRowVM> Members { get; set; } = new();
    }

    public class MemberRowVM
    {
        public int MemberId { get; set; }          
        public string UserId { get; set; } = "";
        public string UserName { get; set; } = "";
        public string Email { get; set; } = "";
        public ProjectRole Role { get; set; }
    }
}
