using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using DentalClinic.Models;

namespace DentalClinic.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;  // ← ДОБАВЛЕНО

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole> roleManager)  // ← ДОБАВЛЕНО
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;  // ← ДОБАВЛЕНО
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = new ApplicationUser
                {
                    UserName = model.Email,
                    Email = model.Email,
                    PhoneNumber = model.PhoneNumber,
                    FullName = model.FullName,
                    EmailConfirmed = true
                };

                var result = await _userManager.CreateAsync(user, model.Password);

                if (result.Succeeded)
                {
                    // ✅ Берём роль Patient ИЗ ТАБЛИЦЫ AspNetRoles
                    var patientRole = await _roleManager.FindByNameAsync("Patient");
                    if (patientRole != null)
                    {
                        await _userManager.AddToRoleAsync(user, patientRole.Name);
                    }
                    else
                    {
                        // Если роль вдруг не создана — создаём
                        await _roleManager.CreateAsync(new IdentityRole("Patient"));
                        patientRole = await _roleManager.FindByNameAsync("Patient");
                        await _userManager.AddToRoleAsync(user, patientRole!.Name);
                    }

                    await _signInManager.SignInAsync(user, isPersistent: false);
                    return RedirectToAction("Index", "Home");
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

    

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }
    }
}