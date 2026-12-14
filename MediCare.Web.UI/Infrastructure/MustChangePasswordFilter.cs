using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace MediCare.Web.UI.Infrastructure;

/// <summary>
/// Task 20: a user who got a temporary password from the Super Admin must choose their own password first.
/// Until then every page (except the Account pages and public pages) sends them to "Change password".
/// </summary>
public class MustChangePasswordFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var user = context.HttpContext.User;

        if (user.Identity?.IsAuthenticated == true
            && AccountSecurityHelper.MustChangePassword(user)
            && !IsAllowed(context))
        {
            context.Result = new RedirectToActionResult("ChangePassword", "Account", null);
            return;
        }

        await next();
    }

    // Account pages (change password, logout ...) and public pages always open.
    private static bool IsAllowed(ActionExecutingContext context)
    {
        if (context.ActionDescriptor is ControllerActionDescriptor action
            && action.ControllerName.Equals("Account", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return context.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any();
    }
}
