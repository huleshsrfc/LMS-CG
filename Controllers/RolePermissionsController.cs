using LMS_WEB_APP.Data;
using LMS_WEB_APP.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class RolePermissionsController : Controller
{
    private readonly ApplicationDbContext _context;

    public RolePermissionsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(int roleId)
    {
        var role = await _context.Roles.FindAsync(roleId);
        if (role == null)
        {
            return NotFound();
        }

        var modules = await _context.Modules
            .Include(m => m.SubModules)
            .ToListAsync();

        var existingPermissions = await _context.RolePermissions
            .Where(p => p.RoleId == roleId)
            .ToListAsync();

        var viewModel = new RolePermissionsViewModel
        {
            RoleId = roleId,
            RoleName = role.RoleName,
            Modules = modules.Select(m => new ModulePermissionViewModel
            {
                ModuleId = m.Id,
                ModuleName = m.ModuleName,
                ModuleCanRead = existingPermissions.Any(p => p.ModuleId == m.Id && p.SubModuleId == null && p.CanRead),
                ModuleCanWrite = existingPermissions.Any(p => p.ModuleId == m.Id && p.SubModuleId == null && p.CanWrite),
                SubModules = m.SubModules.Select(sm => new SubModulePermissionViewModel
                {
                    SubModuleId = sm.Id,
                    SubModuleName = sm.SubModuleName,
                    CanRead = existingPermissions.Any(p => p.ModuleId == m.Id && p.SubModuleId == sm.Id && p.CanRead),
                    CanWrite = existingPermissions.Any(p => p.ModuleId == m.Id && p.SubModuleId == sm.Id && p.CanWrite)
                }).ToList()
            }).ToList()
        };

        return View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> SavePermissions(RolePermissionsViewModel model)
    {
        var existingPermissions = await _context.RolePermissions
            .Where(p => p.RoleId == model.RoleId)
            .ToListAsync();

        _context.RolePermissions.RemoveRange(existingPermissions);

        foreach (var module in model.Modules)
        {
            // Save module-level permissions (with null SubModuleId)
            if (module.ModuleCanRead || module.ModuleCanWrite)
            {
                _context.RolePermissions.Add(new RolePermission
                {
                    RoleId = model.RoleId,
                    ModuleId = module.ModuleId,
                    SubModuleId = null,
                    CanRead = module.ModuleCanRead,
                    CanWrite = module.ModuleCanWrite
                });
            }

            // Save submodule permissions only if module has write access
            if (module.ModuleCanWrite)
            {
                foreach (var sub in module.SubModules)
                {
                    if (sub.CanRead || sub.CanWrite)
                    {
                        _context.RolePermissions.Add(new RolePermission
                        {
                            RoleId = model.RoleId,
                            ModuleId = module.ModuleId,
                            SubModuleId = sub.SubModuleId,
                            CanRead = sub.CanRead,
                            CanWrite = sub.CanWrite
                        });
                    }
                }
            }
        }
        await _context.SaveChangesAsync();
        return RedirectToAction("Index", new { roleId = model.RoleId });
    }
}
