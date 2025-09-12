using LMS_WEB_APP.Data;
using LMS_WEB_APP.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class UserPermissionsController : Controller
{
    private readonly ApplicationDbContext _context;

    public UserPermissionsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(int userId)
    {
        // int parsedUserId = int.TryParse(userId, out var tempId) ? tempId : 0;

        var user = await _context.Users.FindAsync(userId);
        // if (user == null) return NotFound();
        if (user == null)
        {
            return NotFound();
        }

        var modules = await _context.Modules
            .Include(m => m.SubModules)
            .ToListAsync();

        // int parsedUserId = int.TryParse(userId, out var tempId) ? tempId : 0;
        var existingPermissions = await _context.UserPermissions
            .Where(p => p.UserId == userId)
            .ToListAsync();

        var vm = new UserPermissionsViewModel
        {
            UserId = user.Id.ToString(),
            UserName = user.Username,
            Modules = modules.Select(m => new ModulePermissionViewModel
            {
                ModuleId = m.Id,
                ModuleName = m.ModuleName,
                ModuleCanRead = existingPermissions.Any(p => p.ModuleId == m.Id && p.CanRead),
                ModuleCanWrite = existingPermissions.Any(p => p.ModuleId == m.Id && p.CanWrite),
                SubModules = m.SubModules.Select(s => new SubModulePermissionViewModel
                {
                    SubModuleId = s.Id,
                    SubModuleName = s.SubModuleName,
                    CanRead = existingPermissions.Any(p => p.SubModuleId == s.Id && p.CanRead),
                    CanWrite = existingPermissions.Any(p => p.SubModuleId == s.Id && p.CanWrite)
                }).ToList()
            }).ToList()
        };

        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> SaveUserPermissions(UserPermissionsViewModel model)
    {
        int parsedUserId = int.TryParse(model.UserId, out var tempId) ? tempId : 0;
        var existing = _context.UserPermissions.Where(p => p.UserId == parsedUserId);
        _context.UserPermissions.RemoveRange(existing);

        foreach (var module in model.Modules)
        {
            _context.UserPermissions.Add(new UserPermission
            {
                UserId = parsedUserId,
                ModuleId = module.ModuleId,
                CanRead = module.ModuleCanRead,
                CanWrite = module.ModuleCanWrite
            });

            foreach (var sub in module.SubModules)
            {
                _context.UserPermissions.Add(new UserPermission
                {
                    UserId = parsedUserId,
                    ModuleId = module.ModuleId,
                    SubModuleId = sub.SubModuleId,
                    CanRead = sub.CanRead,
                    CanWrite = sub.CanWrite
                });
            }
        }
        await _context.SaveChangesAsync();
        return RedirectToAction("Index", new { userId = parsedUserId });
    }
}
