using LMS_WEB_APP.Data;
using LMS_WEB_APP.Models;
using Microsoft.AspNetCore.Mvc;
using System.Linq;

namespace LMS_WEB_APP.Controllers
{
    public class RolesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RolesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Roles
        public IActionResult Index()
        {
            var currentRole = HttpContext.Session.GetString("RoleName");

            var roles = _context.Roles.ToList();

            if (!string.IsNullOrEmpty(currentRole))
            {
                if (currentRole.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase) ||
                    currentRole.Equals("Admin", StringComparison.OrdinalIgnoreCase))
                {
                    // ✅ SuperAdmin and Admin should NOT see SuperAdmin role
                    roles = roles.Where(r => !r.RoleName.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase)).ToList();
                }
                else
                {
                    // ✅ Other roles can only see their own role
                    roles = roles.Where(r => r.RoleName.Equals(currentRole, StringComparison.OrdinalIgnoreCase)).ToList();
                }
            }

            ViewBag.Modules = _context.Modules.ToList();
            ViewBag.SubModules = _context.SubModules.ToList();
            return View(roles);
        }

        // POST: Roles/Create
        [HttpPost]
        public IActionResult CreateRole(Role role)
        {
            var currentRole = HttpContext.Session.GetString("RoleName");

            if (ModelState.IsValid)
            {
                // ✅ Block creating SuperAdmin role for everyone
                if (role.RoleName.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase))
                {
                    return Json(new { success = false, message = "Creating SuperAdmin role is not allowed." });
                }

                // ✅ Optional: Prevent lower roles from creating higher roles
                if (!string.IsNullOrEmpty(currentRole))
                {
                    if (!currentRole.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase) &&
                        !currentRole.Equals("Admin", StringComparison.OrdinalIgnoreCase))
                    {
                        // Example rule: other roles can only create their own role
                        if (!role.RoleName.Equals(currentRole, StringComparison.OrdinalIgnoreCase))
                        {
                            return Json(new { success = false, message = "You cannot create higher-privileged roles." });
                        }
                    }
                }

                role.CreatedBy = HttpContext.Session.GetInt32("UserId") ?? 0; // Replace with actual user ID from session
                role.CreatedAt = DateTime.UtcNow;
                _context.Roles.Add(role);
                _context.SaveChanges();
                return Json(new { success = true, message = "Role saved successfully!" });
            }

            return Json(new { success = false, message = "Invalid data." });
        }
    }
}
