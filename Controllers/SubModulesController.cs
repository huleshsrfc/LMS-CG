using LMS_WEB_APP.Data;
using LMS_WEB_APP.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace LMS_WEB_APP.Controllers
{
    public class SubModulesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SubModulesController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var subModules = await _context.SubModules.Include(s => s.Module).ToListAsync();
            ViewBag.Modules = _context.Modules.ToList();
            return View(subModules);
        }

        [HttpPost]
        public async Task<IActionResult> CreateSubModule(SubModule subModule)
        {
            if (ModelState.IsValid)
            {
                // subModule.CreatedBy = 1; // Use actual logged-in user ID if available
                _context.SubModules.Add(subModule);
                await _context.SaveChangesAsync();
                return Json(new { success = true, message = "Sub-Module created successfully!" });
            }
            return Json(new { success = false, message = "Invalid data." });
        }
    }
}
