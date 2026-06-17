using CodeRoom.Core.Entities;
using CodeRoom.Data.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CodeRoom.Controllers
{
    public class ProfileController:Controller
    {
        private readonly UserManager<AppUser> _userManager; 
        private readonly SignInManager<AppUser> _signInManager;
        private readonly AppDbContext _context;

        public ProfileController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager,AppDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
        }

       
        public IActionResult Index()
        {
            return View();
        }


        [HttpPost]
        [ValidateAntiForgeryToken] 
        public async Task<IActionResult> DeleteMyAccount()
        {
           
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return NotFound("İstifadəçi tapılmadı.");
            }

          
            var userProjects = _context.Projects.Where(p => p.OwnerUserId == user.Id).ToList();

            if (userProjects.Any())
            {
               
                var projectIds = userProjects.Select(p => p.Id).ToList();

               
                var relatedMembers = _context.ProjectMembers.Where(pm => projectIds.Contains(pm.ProjectId)).ToList();

                if (relatedMembers.Any())
                {
                    _context.ProjectMembers.RemoveRange(relatedMembers);
                }

               
                _context.Projects.RemoveRange(userProjects);

              
                await _context.SaveChangesAsync();
            }
           
            var result = await _userManager.DeleteAsync(user);

            if (result.Succeeded)
            {
              
                await _signInManager.SignOutAsync();

               
                return RedirectToAction("Index", "Home");
            }

           
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View("Index");
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateUsername(string newUsername)
        {
           
            if (string.IsNullOrWhiteSpace(newUsername))
            {
                ModelState.AddModelError(string.Empty, "İstifadəçi adı boş ola bilməz.");
                return View("Index"); 
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound("İstifadəçi tapılmadı.");

           
            if (user.UserName == newUsername)
            {
                return RedirectToAction("Index");
            }

           
            var userExists = await _userManager.FindByNameAsync(newUsername);
            if (userExists != null)
            {
                ModelState.AddModelError(string.Empty, "Bu istifadəçi adı artıq məşğuldur. Başqasını seçin.");
                return View("Index");
            }

          
            var result = await _userManager.SetUserNameAsync(user, newUsername);
            if (result.Succeeded)
            {
                
                await _signInManager.RefreshSignInAsync(user);

                TempData["SuccessMessage"] = "İstifadəçi adınız uğurla yeniləndi!";
                return RedirectToAction("Index");
            }

          
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View("Index");
        }

    }
}
