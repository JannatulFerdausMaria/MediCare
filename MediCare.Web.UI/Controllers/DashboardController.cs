
using MediCare.Framework;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers
{
    [Authorize(Roles = "SystemAdministrator")]
    [Route(UrlRewrite.AdminUrl.Dashboard)]
    public class DashboardController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
