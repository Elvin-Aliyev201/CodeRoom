using CodeRoom.Core.Entities;
using CodeRoom.Services.Implementations;
using CodeRoom.ViewModels.Account;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;


namespace CodeRoom.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly IEmailSender _emailSender;
        private readonly IWebHostEnvironment _env;

        public AccountController(UserManager<AppUser> userManager,SignInManager<AppUser> signInManager, IEmailSender emailSender, IWebHostEnvironment env)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _emailSender = emailSender;
            _env = env;
        }


        [HttpGet]
        public IActionResult Register()
        {
           if(User.Identity?.IsAuthenticated==true) return RedirectToAction(nameof(HomeController.Index), "Home");
           return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]

        public async Task<IActionResult> Register(RegisterVM register)
        {
            if (User.Identity?.IsAuthenticated == true) return RedirectToAction(nameof(HomeController.Index), "Home");

            if (!ModelState.IsValid)
            {
                return View(register);
            }

            AppUser user = new()
            {
                Name = register.Name,
                Email = register.Email,
                UserName = register.Username,
                Surname = register.Surname,
            };

            IdentityResult result = await _userManager.CreateAsync(user, register.Password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                return View(register);
            }

      
            try
            {
                var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);

                var confirmationLink = Url.Action("ConfirmEmail", "Account", new { userId = user.Id, token = token }, Request.Scheme);

                string templatePath = Path.Combine(_env.WebRootPath, "EmailTemplates", "ConfirmEmail.html");
                string emailBody = await System.IO.File.ReadAllTextAsync(templatePath);

                emailBody = emailBody.Replace("{{UserName}}", user.Name)
                                     .Replace("{{Link}}", confirmationLink);

                await _emailSender.SendEmailAsync(user.Email, "CodeRoom - Hesabın Təsdiqlənməsi", emailBody);
            }
            catch (Exception ex)
            {
                
                await _userManager.DeleteAsync(user);

               
                ModelState.AddModelError(string.Empty, "Sistem xətası: " + ex.Message);
                return View(register);
            }

            TempData["Success"] = "Qeydiyyat uğurludur! Sizin emailinizə bir təsdiq mesajı göndərdik. Zəhmət olmasa yoxlayın.";

          
            return RedirectToAction("Index", "Home");
        }
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginVM loginVM, string? returnURL = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction(nameof(HomeController.Index), "Home");

            ViewBag.ReturnUrl = returnURL;

            if (!ModelState.IsValid)
                return View(loginVM);

            var input = loginVM.UsernameOrEmail.Trim();

            AppUser? user = await _userManager.FindByNameAsync(input)
                         ?? await _userManager.FindByEmailAsync(input);

            if (user is null)
            {
                ModelState.AddModelError(string.Empty, "Username or Email or Password is incorrect");
                return View(loginVM);
            }

            var result = await _signInManager.PasswordSignInAsync(
                user,
                loginVM.Password,
                loginVM.IsPersistent,
                lockoutOnFailure: true
            );

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty, "Your account is temporarily locked. Please try again later.");
                return View(loginVM);
            }

            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, "Username or Email or Password is incorrect");
                return View(loginVM);
            }

            if (!string.IsNullOrWhiteSpace(returnURL) && Url.IsLocalUrl(returnURL))
                return Redirect(returnURL);

            return RedirectToAction(nameof(HomeController.Index), "Home");
        }

        

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(HomeController.Index), "Home");
        }




        [HttpGet]
        public async Task<IActionResult> ConfirmEmail(string userId, string token)
        {
            
            if (userId == null || token == null)
            {
                TempData["Error"] = "Təsdiqləmə linki etibarsızdır.";
                return RedirectToAction("Login");
            }

           
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                TempData["Error"] = "Belə bir istifadəçi tapılmadı.";
                return RedirectToAction("Login");
            }

            var result = await _userManager.ConfirmEmailAsync(user, token);
            if (result.Succeeded)
            {
                TempData["Success"] = "Hesabınız uğurla təsdiqləndi! İndi daxil ola bilərsiniz.";
                return RedirectToAction("Login");
            }

            TempData["Error"] = "Təsdiqləmə zamanı xəta baş verdi. Linkin vaxtı keçmiş ola bilər.";
            return RedirectToAction("Login");
        }




    }
}
