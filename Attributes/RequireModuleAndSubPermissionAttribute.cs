using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace LMS_WEB_APP.Attributes
{
    public class RequireModuleAndSubPermissionAttribute : TypeFilterAttribute
    {
        public RequireModuleAndSubPermissionAttribute(string moduleName, string subModuleName, bool requireWrite = false)
            : base(typeof(RequireModuleAndSubPermissionFilter))
        {
            Arguments = new object[] { moduleName, subModuleName, requireWrite };
        }
    }
}
