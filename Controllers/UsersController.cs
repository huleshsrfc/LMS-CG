using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using LMS_WEB_APP.Models;
using LMS_WEB_APP.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LMS_WEB_APP.Controllers;

public class UsersController : Controller
{
    private readonly ILogger<UsersController> _logger;
    private readonly ApplicationDbContext _context; // Add context

    public UsersController(ILogger<UsersController> logger, ApplicationDbContext context)
    {
        _logger = logger;
        _context = context;
    }

    public IActionResult Index()
    {
        var currentRole = HttpContext.Session.GetString("RoleName");

        var roles = _context.Roles.ToList();

        if (!string.IsNullOrEmpty(currentRole))
        {
            // ✅ Both SuperAdmin & Admin cannot assign SuperAdmin role
            if (currentRole.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase) ||
                currentRole.Equals("Admin", StringComparison.OrdinalIgnoreCase))
            {
                roles = roles.Where(r => !r.RoleName.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase)).ToList();
            }
            else
            {
                // Other roles can only assign their own role (optional rule)
                roles = roles.Where(r => r.RoleName.Equals(currentRole, StringComparison.OrdinalIgnoreCase)).ToList();
            }
        }

        ViewBag.Branches = _context.Branches.ToList();
        ViewBag.Roles = roles;

        return View();
    }

    [HttpPost]
    public JsonResult CreateUser(User user)
    {
        var currentRole = HttpContext.Session.GetString("RoleName");

        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
            return Json(new { success = false, message = "Invalid data.", errors });
        }

        var role = _context.Roles.FirstOrDefault(r => r.Id == user.RoleId);
        if (role != null && currentRole != null)
        {
            // ✅ No one (even SuperAdmin) can create SuperAdmin users
            if (role.RoleName.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase))
            {
                return Json(new { success = false, message = "Creating SuperAdmin users is not allowed." });
            }
        }

        var hasher = new PasswordHasher<User>();
        user.Password = hasher.HashPassword(user, user.Name + "@123");

        _context.Users.Add(user);
        _context.SaveChanges();

        return Json(new { success = true, message = "User saved successfully!" });
    }

    [HttpGet]
    public IActionResult GetAll()
    {
        var currentRole = HttpContext.Session.GetString("RoleName");
        
        var users = _context.Users
            .Include(u => u.Role)
            .Select(u => new
            {
                u.Id,
                u.Name,
                u.Phone,
                RoleName = u.Role.RoleName,
                u.Branch
            })
            .ToList();

        if (!string.IsNullOrEmpty(currentRole))
        {
            // ✅ SuperAdmin and Admin cannot see SuperAdmin users
            if (currentRole.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase) ||
                currentRole.Equals("Admin", StringComparison.OrdinalIgnoreCase))
            {
                users = users.Where(u => !u.RoleName.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase)).ToList();
            }
            else
            {
                // Other roles can only see their own role (optional rule)
                users = users.Where(u => u.RoleName.Equals(currentRole, StringComparison.OrdinalIgnoreCase)).ToList();
            }
        }

        return Json(users);
    }
}