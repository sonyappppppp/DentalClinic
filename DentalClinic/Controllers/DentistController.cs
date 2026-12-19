using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DentalClinic.Controllers
{
    [Authorize(Roles = "Dentist")]
    public class DentistController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Appointments()
        {
            // Здесь будет список записей на приём для врача
            return View();
        }

        public IActionResult Schedule()
        {
            // Расписание врача
            return View();
        }
    }
}