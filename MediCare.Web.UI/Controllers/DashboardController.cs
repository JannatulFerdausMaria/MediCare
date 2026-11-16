using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers
{
    public class DashboardController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
