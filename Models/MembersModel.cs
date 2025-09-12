using System.ComponentModel.DataAnnotations;

namespace LMS_WEB_APP.Models
{
    public class Members
    {
        public int Id { get; set; }

        [Required]
        public string? Name { get; set; }

        [Required]
        public string? MemberCode { get; set; }

        [Required]
        public int BranchId { get; set; }
        public Branch? Branch { get; set; }

        public int? ClerkName { get; set; }

        [Required]
        public int EmployeeId { get; set; }

        [Required]
        [Phone]
        public string? MobileNumber { get; set; }

        [Required]
        [EmailAddress]
        public string? EmailId { get; set; }

        [Required]
        public DateTime DateOfBirth { get; set; }

        [Required]
        public string? Gender { get; set; }

        [Required]
        [StringLength(12, MinimumLength = 12, ErrorMessage = "Aadhar number must be 12 digits")]
        [RegularExpression(@"^\d{12}$", ErrorMessage = "Aadhar number must contain only digits")]
        public string? Aadhar { get; set; }

        [Required]
        [StringLength(10, MinimumLength = 10, ErrorMessage = "PAN number must be 10 characters")]
        [RegularExpression(@"^[A-Z]{5}[0-9]{4}[A-Z]{1}$", ErrorMessage = "Invalid PAN format")]
        public string? Pan { get; set; }

        [Required]
        public bool Status { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public int CreatedBy { get; set; }

        public int UpdatedBy { get; set; }

        // Navigation property
        // public virtual ICollection<SubModule> SubModules { get; set; } = new List<SubModule>();
    }
}
