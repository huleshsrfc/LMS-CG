using System.ComponentModel.DataAnnotations;

namespace LMS_WEB_APP.Models
{
    public class Role
    {
        public int Id { get; set; }

        [Required]
        public string? RoleName { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public int CreatedBy { get; set; }
    }
}
