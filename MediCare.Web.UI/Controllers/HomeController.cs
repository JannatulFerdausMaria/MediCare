using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Web.UI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace MediCare.Web.UI.Controllers
{
    /// <summary>
    /// Public home page: search box, departments, featured doctors.
    /// Task 19: public page, open without login ([AllowAnonymous] because Program.cs now needs a login by default).
    /// </summary>
    [AllowAnonymous]
    public class HomeController : Controller
    {
        private readonly IDoctorDirectoryFacade _directoryFacade;

        public HomeController(IDoctorDirectoryFacade directoryFacade)
        {
            _directoryFacade = directoryFacade;
        }

        public async Task<IActionResult> Index()
        {
            var options = await _directoryFacade.GetFilterOptionsAsync();

            var model = new HomeViewModel
            {
                Options = options,
                Departments = await _directoryFacade.GetDepartmentsAsync(),
                DoctorCount = await _directoryFacade.CountDoctorsAsync(),
                BranchCount = options.Branches.Count,
                FeaturedDoctors = (await _directoryFacade.SearchAsync(
                    new DoctorSearchFilter { Sort = "experience" }, 6)).Doctors
            };

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
