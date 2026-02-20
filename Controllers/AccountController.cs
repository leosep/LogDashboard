using LogDashboardApp.Models;
using LogDashboardApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Threading.Tasks;

namespace LogDashboardApp.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IAuditService _auditService;

        public AccountController(
            SignInManager<IdentityUser> signInManager, 
            UserManager<IdentityUser> userManager,
            IAuditService auditService)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _auditService = auditService;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string email, string password)
        {
            // Validate input parameters
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ModelState.AddModelError(string.Empty, "Email and password are required.");
                return View();
            }

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                // Log failed login for audit - user not found
                await _auditService.LogLoginAsync(
                    email,
                    email,
                    HttpContext,
                    false,
                    "User not found");
                ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                return View();
            }

            var result = await _signInManager.PasswordSignInAsync(user.UserName!, password, isPersistent: false, lockoutOnFailure: true);
            
            if (result.Succeeded)
            {
                // Log successful login for audit
                await _auditService.LogLoginAsync(
                    user.Id,
                    email,
                    HttpContext,
                    true);

                return RedirectToAction("Index", "Dashboard");
            }

            // Log failed login for audit
            await _auditService.LogLoginAsync(
                user.Id,
                email,
                HttpContext,
                false,
                result.IsLockedOut ? "Account locked out" : "Invalid password");

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty, "Account is locked out. Please try again later.");
            }
            else
            {
                ModelState.AddModelError(string.Empty, "Invalid login attempt.");
            }
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            var user = await _signInManager.UserManager.GetUserAsync(User);
            var userName = user?.UserName ?? "Unknown";
            var userId = user?.Id ?? "Unknown";

            await _signInManager.SignOutAsync();
            
            // Log logout for audit
            await _auditService.LogLogoutAsync(userId, userName, HttpContext);

            return RedirectToAction("Login", "Account");
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid && !string.IsNullOrEmpty(model.Password))
            {
                var user = new IdentityUser { UserName = model.Email, Email = model.Email };
                var result = await _userManager.CreateAsync(user, model.Password);

                if (result.Succeeded)
                {
                    // Assign default Viewer role to new users
                    await _userManager.AddToRoleAsync(user, ApplicationRoles.Viewer);
                    
                    return RedirectToAction("Login");
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }
            return View(model);
        }
    }
}
