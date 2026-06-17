using CodeRoom.Core.Entities;
using CodeRoom.Core.Enums;
using CodeRoom.Core.Extensions;
using CodeRoom.Data.Context;
using CodeRoom.Hubs;
using CodeRoom.Services.Interfaces;
using CodeRoom.ViewModels.WorkSpace;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;


namespace CodeRoom.Controllers
{
    [Authorize]
    [Route("workspace")]
    public class WorkSpaceController : Controller
    {
        private readonly IWorkspaceService _workspaceService;
        private readonly IProjectAuthorizationService _authorizationService;
        private readonly AppDbContext _context;
        private readonly ISnapshotService _snapshotService;
        private readonly IHubContext<WorkspaceHub> _hubContext;
        private readonly IActivityLogger _activityLogger;

        public WorkSpaceController(IWorkspaceService workspaceService,IProjectAuthorizationService authorizationService,AppDbContext context,ISnapshotService snapshotService,IHubContext<WorkspaceHub> hubContext,IActivityLogger activityLogger)
        {
            _workspaceService = workspaceService;
            _authorizationService = authorizationService;
            _context = context;
            _snapshotService = snapshotService;
            _hubContext = hubContext;
            _activityLogger = activityLogger;
        }

        [HttpGet("{projectId}")]

        public async Task<IActionResult> Open(int projectId, [FromQuery] int? fileId)
        {
            var userId = User.GetUserId();

          
            if (!await _authorizationService.IsMemberAsync(projectId, userId))
                return Forbid();

           
            var member = await _context.ProjectMembers
                .FirstOrDefaultAsync(m => m.ProjectId == projectId && m.UserId == userId);
            bool isReadOnly = member?.Role == Core.Enums.ProjectRole.Viewer;

            var project = await _context.Projects.FindAsync(projectId);
            if (project == null) return NotFound();

           
            await _workspaceService.EnsureDefaultFilesAsync(projectId);

           
            var files = await _workspaceService.GetProjectFilesAsync(projectId);

           
            FileEntry? activeFileEntity = null;

            if (fileId.HasValue)
            {
                activeFileEntity = files.FirstOrDefault(f => f.Id == fileId.Value);
                if (activeFileEntity == null)
                {
                   
                    return RedirectToAction("Open", new { projectId = projectId });
                }
            }
            else
            {
               
                activeFileEntity = files.FirstOrDefault(f => f.Name == "index.html") ?? files.FirstOrDefault();
            }

            if (activeFileEntity == null) return NotFound("Bu layihədə fayl tapılmadı.");

           
            var vm = new WorkspaceVM
            {
                ProjectId = projectId,
                ProjectName = project.Name,
                IsReadOnly = isReadOnly,
                Files = files.Select(f => new FileItemVM
                {
                    Id = f.Id,
                    Name = f.Name,
                    IsActive = f.Id == activeFileEntity.Id
                }).ToList(),
                ActiveFile = new ActiveFileVM
                {
                    Id = activeFileEntity.Id,
                    Name = activeFileEntity.Name,
                    Content = activeFileEntity.Content,
                    Language = activeFileEntity.Language
                }
            };

            return View(vm);
        }


      [HttpGet("/workspace/{projectId}/file/{fileId}")]
        public async Task<IActionResult> GetFileContent(int projectId, int fileId)
        {
            string userId = User.GetUserId();

            if (!await _authorizationService.IsMemberAsync(projectId, userId))
                return StatusCode(403, "Bu layiheye giris icazeniz yoxdur!");

            FileEntry file = await _workspaceService.GetFileByIdAsync(projectId, fileId);

            if (file == null) return NotFound("Fayl tapilmadi ve ya size aid deyil");

            return Json(new { id = file.Id, name = file.Name, content = file.Content, language = file.Language });
        }

      

       
        [HttpPost("{projectId}/file/add")]
        public async Task<IActionResult> AddFile(int projectId, [FromBody] AddFileRequest request)
        {
            var userId = User.GetUserId();

            var role = await _authorizationService.GetRoleAsync(projectId, userId);
            if (role == null || role == ProjectRole.Viewer)
                return StatusCode(403, "Fayl yaratmaq üçün icazəniz yoxdur.");

            var result = await _workspaceService.AddFileAsync(projectId, request.FileName);

            return result.Status switch
            {
                FileOperationResult.Success => Json(new { id = result.File!.Id, name = result.File.Name }),
                FileOperationResult.InvalidName => BadRequest("Fayl adı boş ola bilməz."),
                FileOperationResult.DuplicateName => Conflict("Bu adda fayl artıq mövcuddur."),
                _ => StatusCode(500, "Sistem xətası baş verdi.")
            };
        }


        [HttpPost("{projectId}/file/{fileId}/rename")]
        public async Task<IActionResult> RenameFile(int projectId, int fileId, [FromBody] RenameFileRequest request)
        {
            var userId = User.GetUserId();

            var role = await _authorizationService.GetRoleAsync(projectId, userId);
            if (role == null || role == ProjectRole.Viewer)
                return StatusCode(403, "Fayl adını dəyişmək üçün icazəniz yoxdur.");

          
            var status = await _workspaceService.RenameFileAsync(projectId, fileId, request.NewName);

            return status switch
            {
                FileOperationResult.Success => Ok(),
                FileOperationResult.InvalidName => BadRequest("Yeni ad boş ola bilməz."),
                FileOperationResult.DuplicateName => Conflict("Bu adda fayl artıq mövcuddur."),
                FileOperationResult.NotFound => NotFound("Fayl tapılmadı."),
                FileOperationResult.ProjectMismatch => StatusCode(403, "Bu fayl layihəyə aid deyil."),
                _ => StatusCode(500, "Sistem xətası baş verdi.")
            };
        }


        [HttpPost("{projectId}/file/{fileId}/delete")]
        public async Task<IActionResult> DeleteFile(int projectId,int fileId)
        {
            string userId = User.GetUserId();

            var role = await _authorizationService.GetRoleAsync(projectId,userId);

            if (role == null || role == ProjectRole.Viewer)
                return StatusCode(403, "Layihen silmeye icazeniz yoxdur");

            var status = await _workspaceService.DeleteFileAsync(projectId,fileId);

            return status switch
            {
                FileOperationResult.Success => Ok(),
                FileOperationResult.NotFound => NotFound("Fayl tapilmadi"),
                FileOperationResult.ProjectMismatch => StatusCode(403, "Bu Fayl layiheye aid deyil"),
                _ => StatusCode(500, "Sistem xetasi bas verdi")

            };
        }


        [HttpPost("/workspace/{projectId}/file/{fileId}/save")]
        public async Task<IActionResult> SaveContent(int projectId, int fileId, [FromBody] SaveFileRequest request)
        {
            string userId = User.GetUserId();

            var role= await _authorizationService.GetRoleAsync(projectId, userId);

            if (role == ProjectRole.Viewer || role == null)
                return StatusCode(403, "Fayli Yadda saxlamaginiz ucun icazeniz yoxdur");

            var status = await _workspaceService.SaveFileContentAsync(projectId, fileId, request.Content);

            return status switch
            {
                FileOperationResult.Success => Ok(new { message = "Saved", time = DateTime.Now.ToString("HH:mm:ss") }),
                FileOperationResult.NotFound => NotFound("Fayl tapılmadı."),
                FileOperationResult.ProjectMismatch => StatusCode(403, "Bu fayl layihəyə aid deyil."),
                _ => StatusCode(500, "Sistem xətası baş verdi.")
            };
        }



        [HttpPost("/workspace/{projectId}/snapshots/")]

        public async Task<IActionResult> CreateSnapshot(int projectId, [FromBody] string? snapshotName)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if(string.IsNullOrEmpty(userId)) return Unauthorized();

            string finalName = string.IsNullOrWhiteSpace(snapshotName)
                ? $"Snapshot {DateTime.UtcNow.AddHours(4):dd/MM HH:mm}" 
                : snapshotName;


            await _activityLogger.LogAsync(projectId, userId, ActivityActionType.CreatedSnapshot, $"Snapshot yaradıldı: {snapshotName}");

            try
            {
              int snapshotId = await _snapshotService.CreateSnapshotAsync(projectId, userId, finalName);
                return Ok(new { success = true, snapshotId, message = "Snapshot uğurla yaradıldı!" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }

        }


        [HttpGet("/Workspace/{projectId}/snapshots")]
        public async Task<IActionResult> GetSnapshots(int projectId)
        {
            var snapshots = await _snapshotService.GetSnapshotsAsync(projectId);
            return Json(snapshots);
        }




        [HttpPost("/Workspace/{projectId}/snapshots/{snapshotId}/revert")]

        public async Task<IActionResult> RevertSnapshot(int projectId, int snapshotId)
        {

            var userId = User.GetUserId();
            await _activityLogger.LogAsync(projectId, userId, ActivityActionType.RevertedSnapshot, $"Snapshot geri qaytarıldı: ID {snapshotId}");

            try
            {
                await _snapshotService.RevertSnapshotAsync(projectId, snapshotId);
                string groupName = $"project-{projectId}";
                await _hubContext.Clients.Group(groupName).SendAsync("Workspace Reverted");
                return Ok(new { success = true, message = "Workspace uğurla əvvəlki vəziyyətinə qaytarıldı!" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }

        }







    }

    public class AddFileRequest { public string FileName { get; set; } }
    public class RenameFileRequest { public string NewName { get; set; } }

    public class SaveFileRequest
    {
        public string Content  { get; set; }=string.Empty;
    }
}
