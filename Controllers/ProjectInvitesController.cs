
using CodeRoom.Core.Entities;
using CodeRoom.Core.Enums;
using CodeRoom.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CodeRoom.Controllers
{
    [Authorize]
    public class ProjectInvitesController:Controller 
    {
        private readonly IProjectAuthorizationService _projectAuthorization;
        private readonly IProjectInviteService _projectInvite;

        public ProjectInvitesController(IProjectAuthorizationService projectAuthorization,IProjectInviteService projectInvite)
        {
            _projectAuthorization = projectAuthorization;
            _projectInvite = projectInvite;
        }


        [HttpPost("projects/{projectId}/invite")]

        public async Task<IActionResult> Generate(int projectId, [FromForm] ProjectRole role)
        {
            string currentUserId=User.FindFirstValue(ClaimTypes.NameIdentifier);

            bool isOwner = await _projectAuthorization.OwnerOnlyAsync(projectId, currentUserId);
            if (!isOwner) return Forbid ();

            if (role == ProjectRole.Owner) return BadRequest("Owner Rolunda Devet Gonderile Bilmez!");

            var token = await _projectInvite.GenerateInviteAsync(projectId, currentUserId,role);

            var inviteUrl = Url.Action("Join", "ProjectInvites", new { token = token }, Request.Scheme);
            int q = 1;

            return Ok(new { link = inviteUrl });

        }

        [HttpGet("invite/{token}")]

        public async Task<IActionResult> Join(Guid token)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var validation = await _projectInvite.ValidateInviteAsync(token, currentUserId);

            if (validation != InviteValidationResult.Valid)
            {
                TempData["ErrorMessage"] = $"Devet Xetasi: {validation}";

                return RedirectToAction(nameof(HomeController.Index), "Home");
            }

            var invite = await _projectInvite.GetInviteByTokenAsync(token); 

            if (invite == null) { return NotFound(); }

            return View(invite);

        }

        [HttpPost("invite/{token}/accept")]
        public async Task<IActionResult> Accept(Guid token)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

          
            var result = await _projectInvite.AcceptInviteAsync(token, currentUserId);

            if (!result.Success)
            {
                TempData["ErrorMessage"] = "Layihəyə qoşulmaq mümkün olmadı (Link etibarsızdır).";
                return RedirectToAction(nameof(HomeController.Index), "Home");
            }

        
            TempData["SuccessMessage"] = "Layihəyə uğurla qoşuldunuz!";
            return RedirectToAction(nameof(ProjectController.Open), "Project", new { id = result.ProjectId });
        }



    }
}
