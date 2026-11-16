using MediCare.Framework;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers
{
    [Route(UrlRewrite.AdminUrl.Dashboard)]
    public class DashboardController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
