using LMS_WEB_APP.Data;
using LMS_WEB_APP.Models;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace LMS_WEB_APP.Helpers
{
    public class PermissionHelper
    {
        private readonly ApplicationDbContext _context;

        public PermissionHelper(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<bool> HasModuleAndSubModulePermissionAsync(
             int userId,
             string moduleName,
             string subModuleName,
             bool requireWrite,
             bool checkUserPermissions,
             string roleName = null)
        {
            if (checkUserPermissions)
            {
                // ✅ Check User-specific permissions
                var query = _context.UserPermissions
                    .Include(p => p.Module)
                    .Include(p => p.SubModule)
                    .Where(p => p.UserId == userId && p.Module.ModuleName == moduleName);

                if (!string.IsNullOrEmpty(subModuleName))
                    query = query.Where(p => p.SubModule.SubModuleName == subModuleName);

                var userPerm = await query.FirstOrDefaultAsync();

                if (userPerm != null)
                    return requireWrite ? userPerm.CanWrite : (userPerm.CanRead || userPerm.CanWrite);

                return false;
            }
            else
            {
                if (string.IsNullOrEmpty(roleName))
                    return false;

                // ✅ Check Role-based permissions
                var query = _context.RolePermissions
                    .Include(p => p.Module)
                    .Include(p => p.SubModule)
                    .Where(p => p.Role.RoleName == roleName && p.Module.ModuleName == moduleName);

                if (!string.IsNullOrEmpty(subModuleName))
                    query = query.Where(p => p.SubModule.SubModuleName == subModuleName);

                var rolePerm = await query.FirstOrDefaultAsync();

                if (rolePerm != null)
                    return requireWrite ? rolePerm.CanWrite : (rolePerm.CanRead || rolePerm.CanWrite);

                return false;
            }
        }

        public static List<object> GetUserPermissions(HttpContext httpContext, ApplicationDbContext context)
        {
            var roleName = httpContext.Session.GetString("RoleName");
            var userId = httpContext.Session.GetInt32("UserId");

            if (string.IsNullOrEmpty(roleName) || userId == null)
                return new List<object>();

            // ✅ SuperAdmin → everything
            if (roleName.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase))
            {
                var allPermissions = context.Modules
                    .SelectMany(
                        m => context.SubModules.Where(s => s.ModuleId == m.Id).DefaultIfEmpty(),
                        (m, s) => new
                        {
                            moduleName = m.ModuleName,
                            subModuleName = s != null ? s.SubModuleName : null,
                            canRead = true,
                            canWrite = true,
                            source = "SuperAdmin"
                        })
                    .Cast<object>()
                    .ToList();

                return allPermissions;
            }

            // --- Role permissions ---
            var role = context.Roles.FirstOrDefault(r => r.RoleName == roleName);
            var rolePerms = new List<dynamic>();
            if (role != null)
            {
                rolePerms = context.RolePermissions
                    .Where(p => p.RoleId == role.Id)
                    .Select(p => new
                    {
                        moduleName = p.Module.ModuleName,
                        subModuleName = p.SubModule != null ? p.SubModule.SubModuleName : null,
                        canRead = p.CanRead,
                        canWrite = p.CanWrite,
                        source = "Role"
                    }).ToList<dynamic>();
            }

            // --- User permissions ---
            var userPerms = context.UserPermissions
                .Where(p => p.UserId == userId)
                .Select(p => new
                {
                    moduleName = p.Module.ModuleName,
                    subModuleName = p.SubModule != null ? p.SubModule.SubModuleName : null,
                    canRead = p.CanRead,
                    canWrite = p.CanWrite,
                    source = "User"
                }).ToList<dynamic>();

            // --- Merge correctly ---
            var merged = new List<dynamic>();

            // Add role perms first
            merged.AddRange(rolePerms);

            // Apply user overrides
            foreach (var up in userPerms)
            {
                var existing = merged.FirstOrDefault(rp => rp.moduleName == up.moduleName && rp.subModuleName == up.subModuleName);
                if (existing != null)
                {
                    // ✅ Only override if user actually has some "true" permission
                    if (up.canRead || up.canWrite)
                    {
                        merged.Remove(existing);
                        merged.Add(up);
                    }
                }
                else
                {
                    merged.Add(up);
                }
            }

            return merged.Cast<object>().ToList();
        }
    }
}
