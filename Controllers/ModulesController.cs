using LMS_WEB_APP.Data;
using LMS_WEB_APP.Models;
using LMS_WEB_APP.Attributes; // Assuming your custom attribute is placed here
using Microsoft.AspNetCore.Mvc;
using System.Linq;

namespace LMS_WEB_APP.Controllers
{
    public class ModulesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ModulesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Modules
        [RequireModuleAndSubPermission("AccessManagement", "UserManagement", requireWrite: true)]
        public IActionResult Index()
        {
            var modules = _context.Modules.ToList();
            return View(modules);
        }

        // POST: Modules/Create
        [HttpPost]
        // [ValidateAntiForgeryToken]
        // [RequireModuleAndSubPermission("ModuleManagement", "CreateModule", requireWrite: true)]
        public IActionResult CreateModule(Module module)
        {
            if (ModelState.IsValid)
            {
                // Replace this with actual user ID from session/claims
                module.CreatedBy = HttpContext.Session.GetInt32("UserId") ?? 0; // Example: Get user ID from session
                module.CreatedAt = DateTime.UtcNow; // Set creation date to current time

                _context.Modules.Add(module);
                _context.SaveChanges();

                return Json(new { success = true, message = "Module saved successfully!" });
            }

            return Json(new { success = false, message = "Invalid data." });
        }
    }
}
