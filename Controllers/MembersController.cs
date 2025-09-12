using LMS_WEB_APP.Data;
using LMS_WEB_APP.Models;
using LMS_WEB_APP.Attributes; // Assuming your custom attribute is placed here
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace LMS_WEB_APP.Controllers
{
    public class MembersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MembersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Members (Index page)
        public IActionResult Index()
        {
            var branches = _context.Branches.ToList();
            var members = _context.Members.ToList(); // Get all members for display
            ViewBag.Branches = branches;
            return View(members); // Pass members to the view
        }

        // GET: Get all members (API endpoint for AJAX calls)
        [HttpGet]
        public IActionResult GetMembers()
        {
            try
            {
                var members = _context.Members
                    .Include(m => m.Branch) // Assuming you have navigation property
                    .Select(m => new
                    {
                        id = m.Id,
                        name = m.Name,
                        memberCode = m.MemberCode,
                        branchName = m.Branch != null ? m.Branch.BranchName : "Unknown",
                        clerkName = m.ClerkName,
                        employeeId = m.EmployeeId,
                        mobileNumber = m.MobileNumber,
                        emailId = m.EmailId,
                        dateOfBirth = m.DateOfBirth.ToString("yyyy-MM-dd"),
                        gender = m.Gender,
                        aadhar = m.Aadhar,
                        pan = m.Pan,
                        status = m.Status,
                        createdAt = m.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss")
                    })
                    .ToList();

                return Json(new { success = true, data = members });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Create new member
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Members member)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    // Check if member code already exists
                    var existingMember = _context.Members
                        .FirstOrDefault(m => m.MemberCode.ToLower() == member.MemberCode.ToLower());
                    
                    if (existingMember != null)
                    {
                        TempData["Error"] = "Member code already exists!";
                        return RedirectToAction("Index");
                    }

                    // Check if employee ID already exists
                    var existingEmployee = _context.Members
                        .FirstOrDefault(m => m.EmployeeId == member.EmployeeId);
                    
                    if (existingEmployee != null)
                    {
                        TempData["Error"] = "Employee ID already exists!";
                        return RedirectToAction("Index");
                    }

                    // Set additional properties
                    member.CreatedAt = DateTime.Now;
                    member.CreatedBy = 1; // You might want to get this from session/auth
                    member.UpdatedBy = 1; // You might want to get this from session/auth
                    member.Status = true; // Set as active by default

                    // Add to database
                    _context.Members.Add(member);
                    _context.SaveChanges();

                    TempData["Success"] = "Member created successfully!";
                    return RedirectToAction("Index");
                }
                else
                {
                    // Get validation errors
                    var errors = ModelState
                        .Where(x => x.Value.Errors.Count > 0)
                        .Select(x => new { Field = x.Key, Errors = x.Value.Errors.Select(e => e.ErrorMessage) })
                        .ToList();

                    string errorMessage = string.Join("; ", errors.SelectMany(x => x.Errors));
                    TempData["Error"] = $"Validation failed: {errorMessage}";
                    
                    return RedirectToAction("Index");
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error creating member: {ex.Message}";
                return RedirectToAction("Index");
            }
        }

        // GET: Get member by ID
        [HttpGet]
        public IActionResult GetMember(int id)
        {
            try
            {
                var member = _context.Members
                    .Include(m => m.Branch)
                    .FirstOrDefault(m => m.Id == id);

                if (member == null)
                {
                    return Json(new { success = false, message = "Member not found" });
                }

                var memberData = new
                {
                    id = member.Id,
                    name = member.Name,
                    memberCode = member.MemberCode,
                    branchId = member.BranchId,
                    branchName = member.Branch?.BranchName ?? "Unknown",
                    clerkName = member.ClerkName,
                    employeeId = member.EmployeeId,
                    mobileNumber = member.MobileNumber,
                    emailId = member.EmailId,
                    dateOfBirth = member.DateOfBirth.ToString("yyyy-MM-dd"),
                    gender = member.Gender,
                    aadhar = member.Aadhar,
                    pan = member.Pan,
                    status = member.Status
                };

                return Json(new { success = true, data = memberData });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Update member
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Update(Members member)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    var existingMember = _context.Members.FirstOrDefault(m => m.Id == member.Id);
                    
                    if (existingMember == null)
                    {
                        TempData["Error"] = "Member not found!";
                        return RedirectToAction("Index");
                    }

                    // Check if member code already exists (excluding current member)
                    var duplicateMemberCode = _context.Members
                        .FirstOrDefault(m => m.MemberCode.ToLower() == member.MemberCode.ToLower() && m.Id != member.Id);
                    
                    if (duplicateMemberCode != null)
                    {
                        TempData["Error"] = "Member code already exists!";
                        return RedirectToAction("Index");
                    }

                    // Update properties
                    existingMember.Name = member.Name;
                    existingMember.MemberCode = member.MemberCode;
                    existingMember.BranchId = member.BranchId;
                    existingMember.ClerkName = member.ClerkName;
                    existingMember.EmployeeId = member.EmployeeId;
                    existingMember.MobileNumber = member.MobileNumber;
                    existingMember.EmailId = member.EmailId;
                    existingMember.DateOfBirth = member.DateOfBirth;
                    existingMember.Gender = member.Gender;
                    existingMember.Aadhar = member.Aadhar;
                    existingMember.Pan = member.Pan;
                    existingMember.Status = member.Status;
                    existingMember.UpdatedBy = 1; // You might want to get this from session/auth

                    _context.SaveChanges();
                    TempData["Success"] = "Member updated successfully!";
                    return RedirectToAction("Index");
                }
                else
                {
                    var errors = ModelState
                        .Where(x => x.Value.Errors.Count > 0)
                        .Select(x => new { Field = x.Key, Errors = x.Value.Errors.Select(e => e.ErrorMessage) })
                        .ToList();

                    string errorMessage = string.Join("; ", errors.SelectMany(x => x.Errors));
                    TempData["Error"] = $"Validation failed: {errorMessage}";
                    
                    return RedirectToAction("Index");
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error updating member: {ex.Message}";
                return RedirectToAction("Index");
            }
        }

        // POST: Delete member
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            try
            {
                var member = _context.Members.FirstOrDefault(m => m.Id == id);
                
                if (member == null)
                {
                    return Json(new { success = false, message = "Member not found" });
                }

                _context.Members.Remove(member);
                _context.SaveChanges();

                return Json(new { success = true, message = "Member deleted successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error deleting member: {ex.Message}" });
            }
        }

        // GET: Toggle member status
        [HttpPost]
        public IActionResult ToggleStatus(int id)
        {
            try
            {
                var member = _context.Members.FirstOrDefault(m => m.Id == id);
                
                if (member == null)
                {
                    return Json(new { success = false, message = "Member not found" });
                }

                member.Status = !member.Status;
                member.UpdatedBy = 1; // You might want to get this from session/auth
                _context.SaveChanges();

                return Json(new { 
                    success = true, 
                    message = $"Member status changed to {(member.Status ? "Active" : "Inactive")}", 
                    newStatus = member.Status 
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}