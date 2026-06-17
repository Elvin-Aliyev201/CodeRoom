using CodeRoom.Core.Entities;
using CodeRoom.Core.Enums;
using CodeRoom.Data.Context;
using CodeRoom.Services.Interfaces;
using CodeRoom.ViewModels.Project;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;



namespace CodeRoom.Controllers
{
    [Authorize]
    [Route("projects")]
    public class ProjectController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<AppUser> _userManager;
        private readonly IProjectAuthorizationService _auth;
        private readonly IMemberService _memberService;
        private readonly IChatService _chatService;

        public ProjectController(AppDbContext context,UserManager<AppUser> userManager, IProjectAuthorizationService auth,IMemberService memberService,IChatService chatService)
        {
            _context = context;
            _userManager = userManager;
            _auth = auth;
            _memberService = memberService;
            _chatService = chatService;
        }


        [HttpGet("")]
        [Authorize]
        public async Task<IActionResult> Index(int page = 1)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

            int pageSize = 6;

          
            var query = _context.ProjectMembers
                .AsNoTracking()
                .Where(pm => pm.UserId == userId);

          
            int totalCount = await query.CountAsync();
            int totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

         
            if (page > totalPages && totalPages > 0) page = totalPages;
            if (page < 1) page = 1;

            
            var projects = await query
                .OrderByDescending(pm => pm.Project.CreatedAt) 
                .Skip((page - 1) * pageSize)                   
                .Take(pageSize)                                
                .Select(pm => new ProjectListItemVM
                {
                    Id = pm.ProjectId,
                    Name = pm.Project.Name,
                    Description = pm.Project.Description,
                    CreatedAt = pm.Project.CreatedAt,
                    Role = pm.Role
                })
                .ToListAsync();

          
            var model = new PaginatedProjectVM
            {
                Projects = projects,
                CurrentPage = page,
                TotalPages = totalPages
            };

            return View(model);
        }


        [HttpGet("create")]
        public IActionResult Create()
        {
            return View();
        }

        
        [HttpPost("create")]
        [ValidateAntiForgeryToken]

        public async Task<IActionResult> Create(CreateProjectVM projectVM)
        {
            if (!ModelState.IsValid) return View(projectVM);

            string userId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

            var name = (projectVM.Name ?? "").Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                ModelState.AddModelError(nameof(projectVM.Name), "Project adı boş ola bilməz.");
                return View(projectVM);
            }

            string? description = string.IsNullOrWhiteSpace(projectVM.Description)
                ? null
                : projectVM.Description.Trim();

            bool existName = await _context.Projects
                .AsNoTracking()
                .AnyAsync(p => p.OwnerUserId == userId && p.Name == name);

            if (existName)
            {
                ModelState.AddModelError(nameof(projectVM.Name), "Bu adda project artıq var.");
                return View(projectVM);
            }

            var project = new Project
            {
                Name = name,
                Description = description,
                OwnerUserId = userId
            };

            await using var tx = await _context.Database.BeginTransactionAsync();
            _context.Projects.Add(project);

            try
            {
                await _context.SaveChangesAsync();

                var member = new ProjectMember
                {
                    ProjectId = project.Id,
                    UserId = userId,
                    Role = ProjectRole.Owner,
                    CreatedAt = DateTime.UtcNow
                };

                _context.ProjectMembers.Add(member);
                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                TempData["Success"] = "Layihə uğurla yaradıldı!";
            }
            catch (DbUpdateException)
            {
                await tx.RollbackAsync();
                ModelState.AddModelError(nameof(projectVM.Name), "Bu adda project artıq var.");
                return View(projectVM);
            }

            return RedirectToAction(nameof(Open), new { id = project.Id });
        }



        [HttpGet("{id:int}")]

        public async Task<IActionResult> Open(int id)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

            if (!await _auth.IsMemberAsync(id, userId))
                return Forbid();

            var project = await _context.Projects
                .AsNoTracking()
                .Where(p => p.Id == id)
                .Select(p => new ProjectDashboardVM
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt,
                    Membercount = p.Members.Count(),
                    IsOwner = p.Members.Any(m => m.UserId == userId && m.Role == ProjectRole.Owner),
                    FileCount=p.Files.Count(),
                })
                .FirstOrDefaultAsync();

            if (project is null) return NotFound();

            return View(project);
        }


        [HttpGet("{id:int}/members")]
        public async Task<IActionResult> Members(int id)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

            if (!await _auth.OwnerOnlyAsync(id, userId))
                return Forbid();

            var project = await _context.Projects
                .AsNoTracking()
                .Where(p => p.Id == id)
                .Select(p => new { p.Id, p.Name })
                .FirstOrDefaultAsync();

            if (project == null) return NotFound();

            var members = await _context.ProjectMembers
                 .AsNoTracking()
                 .Where(pm => pm.ProjectId == id)
                 .Select(pm => new MemberRowVM
                 {
                     MemberId = pm.Id,
                     UserId = pm.UserId,
                     UserName = pm.User.UserName!,
                     Email = pm.User.Email!,
                     Role = pm.Role
                 })
                 .OrderBy(m => m.UserName)
                 .ToListAsync();

            var vm = new ProjectMembersVM
            {
                ProjectId = project.Id,
                ProjectName = project.Name,
                IsOwner = true,
                Members = members
            };

            return View(vm);
        }






        [HttpPost("{id:int}/members/add")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddMember(int id, AddMemberVM memberVM)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

            if (!await _auth.OwnerOnlyAsync(id, userId)) return Forbid();

           
            var result = await _memberService.AddMemberAsync(id, memberVM.Query);

            if (result.Success) TempData["Success"] = result.Message;
            else TempData["Error"] = result.Message;

            return RedirectToAction(nameof(Members), new { id });
        }





        [HttpPost("{id:int}/members/change-role")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeRole(int id, ChangeRoleVM vm)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

            if (!await _auth.OwnerOnlyAsync(id, userId)) return Forbid();

           
            var result = await _memberService.ChangeRoleAsync(id, vm.MemberId, vm.NewRole);

            if (result.Success) TempData["Success"] = result.Message;
            else TempData["Error"] = result.Message;

            return RedirectToAction(nameof(Members), new { id });
        }

        [HttpPost("{id:int}/members/remove-member")]
        [ValidateAntiForgeryToken]

        public async Task<IActionResult> RemoveMember(int id, int memberId)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

            if (!await _auth.OwnerOnlyAsync(id, userId)) return Forbid();

         
            var result = await _memberService.RemoveMemberAsync(id, memberId, userId);

            if (result.Success) TempData["Success"] = result.Message;
            else TempData["Error"] = result.Message;

            return RedirectToAction(nameof(Members), new { id });

        }



        [HttpGet("/Workspace/{projectId}/chat/recent")]
        public async Task<IActionResult> GetRecentChat(int projectId, int take = 50, DateTime? beforeDate = null)
        {
            
            var messages = await _chatService.GetRecentAsync(projectId, take, beforeDate);
            return Json(messages);
        }


    }
}



















