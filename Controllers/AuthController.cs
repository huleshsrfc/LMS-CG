using LMS_WEB_APP.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using System.Linq;
using System;

namespace LMS_WEB_APP.Controllers
{
    public class AuthController : Controller
    {
        private readonly Data.ApplicationDbContext _context;
        public AuthController(Data.ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Login(string username, string password)
        {
            var user = _context.Users.FirstOrDefault(u => u.Username == username);
            if (user != null)
            {
                var hasher = new Microsoft.AspNetCore.Identity.PasswordHasher<User>();
                var hashedPassword = user.Password ?? string.Empty;
                var result = hasher.VerifyHashedPassword(user, hashedPassword, password);
                if (result == Microsoft.AspNetCore.Identity.PasswordVerificationResult.Success)
                {
                    HttpContext.Session.SetInt32("UserId", user.Id);
                    HttpContext.Session.SetString("UserName", user.Username ?? string.Empty);
                    HttpContext.Session.SetString("RoleId", user.RoleId?.ToString() ?? string.Empty);

                    var roleName = _context.Roles.FirstOrDefault(r => r.Id == user.RoleId)?.RoleName ?? string.Empty;
                    HttpContext.Session.SetString("RoleName", roleName);
                    
                    HttpContext.Session.SetString("LoginTime", DateTime.Now.ToString());
                    
                    return RedirectToAction("Index", "Home");
                }
            }
            ViewBag.Error = "Invalid username or password.";
            return View();
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}