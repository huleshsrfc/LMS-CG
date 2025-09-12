using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Threading.Tasks;
using LMS_WEB_APP.Helpers;

public class RequireModuleAndSubPermissionFilter : IAsyncActionFilter
{
    private readonly string _moduleName;
    private readonly string _subModuleName;
    private readonly bool _requireWrite;
    private readonly PermissionHelper _permissionHelper;

    public RequireModuleAndSubPermissionFilter(
        string moduleName,
        string subModuleName,
        bool requireWrite,
        PermissionHelper permissionHelper)
    {
        _moduleName = moduleName;
        _subModuleName = subModuleName;
        _requireWrite = requireWrite;
        _permissionHelper = permissionHelper;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var httpContext = context.HttpContext;

        var roleName = httpContext.Session.GetString("RoleName");
        var userIdInt = httpContext.Session.GetInt32("UserId");

        if (string.IsNullOrEmpty(roleName) || userIdInt == null)
        {
            context.Result = new RedirectToActionResult("Login", "Auth", null);
            return;
        }
        
        if (roleName.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase))
        {
            await next();
            return;
        }

        var userId = userIdInt.Value;

        // ✅ First check user-specific permissions
        bool hasPermission = await _permissionHelper.HasModuleAndSubModulePermissionAsync(
            userId, _moduleName, _subModuleName, _requireWrite, checkUserPermissions: true);

        // ✅ If no user-specific permission, fallback to role-based permissions
        if (!hasPermission)
        {
            hasPermission = await _permissionHelper.HasModuleAndSubModulePermissionAsync(
                userId, _moduleName, _subModuleName, _requireWrite, checkUserPermissions: false, roleName: roleName);
        }

        if (!hasPermission)
        {
            context.Result = new ForbidResult();
            return;
        }

        await next();
    }

}
