using System.ComponentModel.DataAnnotations;

namespace LMS_WEB_APP.Models
{
    public class User
    {
        public int Id { get; set; }

        [Required]
        public string? Name { get; set; }

        [Required]
        [EmailAddress]
        public string? Email { get; set; }

        public string? Phone { get; set; }

        [Required]
        public string? Username { get; set; }

        public string? Password { get; set; }

        [Required]
        public int? RoleId { get; set; }

        public Role? Role { get; set; }

        [Required]
        public string? Branch { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        public bool? Status { get; set; } = true;

    }
}
