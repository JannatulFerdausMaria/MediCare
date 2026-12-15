using System.Security.Claims;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediCare.Web.UI.Infrastructure;

/// <summary>
/// Task 22 (FR-03): branch-wise access for staff screens.
/// The user's BranchScope is read once per request and kept in HttpContext.Items.
/// </summary>
public static class BranchAccess
{
    private const string ItemKey = "MediCare.BranchScope";

    public static async Task<BranchScope> BranchScopeAsync(this HttpContext http)
    {
        if (http.Items.TryGetValue(ItemKey, out var cached) && cached is BranchScope scope)
            return scope;

        var user = http.User;
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
        {
            scope = new BranchScope();   // not logged in: nothing
        }
        else
        {
            var roles = AppRoles.AssignableRoles.Where(user.IsInRole).ToList();
            var facade = http.RequestServices.GetRequiredService<IBranchAccessFacade>();
            scope = await facade.GetScopeAsync(userId, roles);
        }

        http.Items[ItemKey] = scope;
        return scope;
    }

    public static Task<BranchScope> BranchScopeAsync(this Controller controller)
        => controller.HttpContext.BranchScopeAsync();

    public static async Task<bool> CanAccessAsync(this HttpContext http, BranchRecord record, long id)
    {
        var scope = await http.BranchScopeAsync();
        if (scope.AllBranches) return true;

        var facade = http.RequestServices.GetRequiredService<IBranchAccessFacade>();
        return await facade.CanAccessAsync(scope, record, id);
    }

    public static async Task<List<T>> FilterByBranchAsync<T>(this HttpContext http, BranchRecord record,
                                                             IEnumerable<T> items, Func<T, long> id)
    {
        var scope = await http.BranchScopeAsync();
        var facade = http.RequestServices.GetRequiredService<IBranchAccessFacade>();
        return await facade.FilterAsync(scope, record, items, id);
    }

    // Insurance screens (Task 18) use their own viewer: give it the same branches.
    public static async Task<InsuranceViewer> WithBranchScopeAsync(this Task<InsuranceViewer> viewerTask, HttpContext http)
    {
        var viewer = await viewerTask;
        var scope = await http.BranchScopeAsync();

        viewer.IsBranchScoped = !scope.AllBranches;
        viewer.BranchIds = scope.AllBranches ? new List<int>() : scope.BranchIds.ToList();
        return viewer;
    }

    // Keeps only the dropdown rows whose value is a record in the user's branches.
    public static async Task<List<SelectListItem>> FilterListAsync(this HttpContext http, BranchRecord record,
                                                                   List<SelectListItem> items)
    {
        return await http.FilterByBranchAsync(record, items, x => long.TryParse(x.Value, out var v) ? v : 0);
    }
}

/// <summary>
/// Task 22 (FR-03): put on a controller or action. When the action has a parameter with this name
/// (route, query or form), the record must be in one of the user's branches, otherwise Access Denied.
/// Several can be used together, e.g. [BranchGuard(BranchRecord.Invoice, "invoiceId")].
/// System Administrator (and staff with all branches) is never stopped.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
public sealed class BranchGuardAttribute : Attribute, IAsyncActionFilter
{
    public BranchGuardAttribute(BranchRecord record, string parameter = "id")
    {
        Record = record;
        Parameter = parameter;
    }

    public BranchRecord Record { get; }
    public string Parameter { get; }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.ActionArguments.TryGetValue(Parameter, out var value) && TryGetId(value, out var id))
        {
            if (!await context.HttpContext.CanAccessAsync(Record, id))
            {
                context.Result = new ForbidResult();   // cookie login -> /Account/AccessDenied
                return;
            }
        }

        await next();
    }

    private static bool TryGetId(object? value, out long id)
    {
        switch (value)
        {
            case int i: id = i; return true;
            case long l: id = l; return true;
            default: id = 0; return false;
        }
    }
}
