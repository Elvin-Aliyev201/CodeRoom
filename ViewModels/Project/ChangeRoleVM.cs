using CodeRoom.Core.Enums;

namespace CodeRoom.ViewModels.Project
{
    public class ChangeRoleVM
    {


        public int ProjectId { get; set; }
        public int MemberId { get; set; }
        public ProjectRole NewRole { get; set; }



    }
}
