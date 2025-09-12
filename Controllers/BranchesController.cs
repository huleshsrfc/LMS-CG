using LMS_WEB_APP.Data;
using LMS_WEB_APP.Models;
using Microsoft.AspNetCore.Mvc;
using System.Linq;

namespace LMS_WEB_APP.Controllers
{
    public class BranchesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public BranchesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Branches
        public IActionResult Index()
        {
            var branches = _context.Branches.ToList();
            return View(branches);
        }

        // POST: Branches/Create
        [HttpPost]
        // [ValidateAntiForgeryToken]
        public IActionResult CreateBranch(Branch branch)
        {
            if (ModelState.IsValid)
            {
                branch.CreatedBy = HttpContext.Session.GetInt32("UserId") ?? 0; // Replace with actual user ID from session
                branch.CreatedAt = DateTime.UtcNow;
                _context.Branches.Add(branch);
                _context.SaveChanges();
                return Json(new { success = true, message = "Branch saved successfully!" });
            }

            return Json(new { success = false, message = "Invalid data." });
        }
    }
}
