
using LMS_WEB_APP.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace LMS_WEB_APP.Controllers
        
{
    public class PermissionController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly Helpers.PermissionHelper _permissionHelper;
        public PermissionController(ApplicationDbContext context)
        {
            _context = context;
            _permissionHelper = new Helpers.PermissionHelper(_context);
        }

        public async Task<IActionResult> Index()
        {
            var roles = await _context.Roles.ToListAsync();
            var modules = await _context.Modules.ToListAsync();
            var subModules = await _context.SubModules.ToListAsync();
            ViewBag.Roles = roles;
            ViewBag.Modules = modules;
            ViewBag.SubModules = subModules;
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetRoleModulePermission(int roleId, int moduleId)
        {
            var perm = await _context.RoleModulePermissions.FirstOrDefaultAsync(p => p.RoleId == roleId && p.ModuleId == moduleId);
            if (perm == null)
                return Json(new { canRead = false, canWrite = false });
            return Json(new { canRead = perm.CanRead, canWrite = perm.CanWrite });
        }

        [HttpGet]
        public async Task<IActionResult> GetRoleSubModulePermission(int roleId, int subModuleId)
        {
            var perm = await _context.RoleSubModulePermissions.FirstOrDefaultAsync(p => p.RoleId == roleId && p.SubModuleId == subModuleId);
            if (perm == null)
                return Json(new { canRead = false, canWrite = false });
            return Json(new { canRead = perm.CanRead, canWrite = perm.CanWrite });
        }

        [HttpPost]
        public async Task<IActionResult> SaveRoleModulePermission(int roleId, int moduleId, int subModuleId, bool canRead, bool canWrite)
        {


            // Validate submodule
            // if (!await _permissionHelper.IsValidSubModule(subModuleId))
            //     return Json(new { success = false, message = "Invalid submodule." });

            // Get parent moduleId
            // var parentModuleId = await _permissionHelper.GetParentModuleId(subModuleId);
            // if (parentModuleId == null || !await _permissionHelper.HasModuleWritePermission(roleId, parentModuleId.Value))
            // {
            //     return Json(new { success = false, message = "Role does not have write permission for the parent module." });
            // }

            var perm = await _context.RoleModulePermissions.FirstOrDefaultAsync(p => p.RoleId == roleId && p.ModuleId == moduleId);
            if (perm == null)
            {
                perm = new LMS_WEB_APP.Models.RoleModulePermission { RoleId = roleId, ModuleId = moduleId, CanRead = canRead, CanWrite = canWrite };
                _context.RoleModulePermissions.Add(perm);
            }
            else
            {
                perm.CanRead = canRead;
                perm.CanWrite = canWrite;
            }
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }

        // [HttpPost]
        // public async Task<IActionResult> SaveRoleSubModulePermission(int roleId, int subModuleId, bool canRead, bool canWrite)
        // {

        //     // Validate submodule
        //     if (!await _permissionHelper.IsValidSubModule(subModuleId))
        //         return Json(new { success = false, message = "Invalid submodule." });

        //     // Get parent moduleId
        //     var parentModuleId = await _permissionHelper.GetParentModuleId(subModuleId);
        //     if (parentModuleId == null || !await _permissionHelper.HasModuleWritePermission(roleId, parentModuleId.Value))
        //     {
        //         return Json(new { success = false, message = "Role does not have write permission for the parent module." });
        //     }

        //     var perm = await _context.RoleSubModulePermissions.FirstOrDefaultAsync(p => p.RoleId == roleId && p.SubModuleId == subModuleId);
        //     if (perm == null)
        //     {
        //         perm = new LMS_WEB_APP.Models.RoleSubModulePermission { RoleId = roleId, SubModuleId = subModuleId, CanRead = canRead, CanWrite = canWrite };
        //         _context.RoleSubModulePermissions.Add(perm);
        //     }
        //     else
        //     {
        //         perm.CanRead = canRead;
        //         perm.CanWrite = canWrite;
        //     }
        //     await _context.SaveChangesAsync();
        //     return Json(new { success = true });
        // }
    }
}
