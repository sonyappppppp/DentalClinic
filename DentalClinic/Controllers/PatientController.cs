using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using DentalClinic.Models;
using System.ComponentModel.DataAnnotations;

namespace DentalClinic.Controllers
{
    [Authorize(Roles = "Patient")]
    public class PatientController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public PatientController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        // GET: Patient/Index — профиль
        public async Task<IActionResult> Index()
        {
            var user = await GetCurrentPatient();
            if (user == null) return RedirectToAction("Login", "Account");

            var model = new PatientProfileViewModel
            {
                Email = user.Email,
                FullName = user.FullName,
                PhoneNumber = user.PhoneNumber ?? "",
                DateOfBirth = user.DateOfBirth?.ToString("yyyy-MM-dd") ?? "",
                
            };

            return View(model);
        }

        // POST: Patient/Update — сохранить изменения
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(PatientProfileViewModel model)
        {
            if (!ModelState.IsValid)
                return View("Index", model);

            var user = await GetCurrentPatient();
            if (user == null) return RedirectToAction("Login", "Account");

            user.FullName = model.FullName;
            user.PhoneNumber = model.PhoneNumber;

            if (!string.IsNullOrEmpty(model.DateOfBirth) && DateTime.TryParse(model.DateOfBirth, out var dob))
                user.DateOfBirth = dob;
            else
                user.DateOfBirth = null;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return View("Index", model);
            }

            // Обновляем куки, чтобы имя в шапке обновилось
            await _signInManager.RefreshSignInAsync(user);

            TempData["SuccessMessage"] = "✅ Данные успешно обновлены";
            return RedirectToAction("Index");
        }

        // POST: Patient/ChangePassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Проверьте правильность заполнения полей";
                return RedirectToAction("Index");
            }

            var user = await GetCurrentPatient();
            if (user == null) return RedirectToAction("Login", "Account");

            var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] = "Ошибка смены пароля: " + string.Join(", ", result.Errors.Select(e => e.Description));
                return RedirectToAction("Index");
            }

            await _signInManager.RefreshSignInAsync(user);
            TempData["SuccessMessage"] = "✅ Пароль успешно изменён";
            return RedirectToAction("Index");
        }

        private async Task<ApplicationUser?> GetCurrentPatient()
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return null;
            return await _userManager.FindByIdAsync(userId);
        }
    }

    public class PatientProfileViewModel
    {
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Введите ФИО")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "ФИО от 2 до 100 символов")]
        [Display(Name = "ФИО")]
        public string FullName { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Неверный формат телефона")]
        [Display(Name = "Телефон")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Display(Name = "Дата рождения")]
        public string DateOfBirth { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
    }

    public class ChangePasswordViewModel
    {
        [Required]
        [DataType(DataType.Password)]
        [Display(Name = "Текущий пароль")]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Минимум 6 символов")]
        [Display(Name = "Новый пароль")]
        public string NewPassword { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "Пароли не совпадают")]
        [Display(Name = "Повторите новый пароль")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}