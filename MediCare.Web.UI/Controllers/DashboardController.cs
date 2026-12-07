using MediCare.Facade.Interface;
using MediCare.Framework;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers
{
    /// <summary>
    /// Admin home dashboard. Task 13: real numbers from the database (was fixed sample numbers before).
    /// </summary>
    [Authorize(Roles = AppRoles.SystemAdministrator)]
    [Route(UrlRewrite.AdminUrl.Dashboard)]
    public class DashboardController : Controller
    {
        private readonly IReportFacade _reportFacade;

        public DashboardController(IReportFacade reportFacade)
        {
            _reportFacade = reportFacade;
        }

        public async Task<IActionResult> Index()
        {
            return View(await _reportFacade.GetAdminDashboardAsync());
        }
    }
}
