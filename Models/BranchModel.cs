using System.ComponentModel.DataAnnotations;

namespace LMS_WEB_APP.Models
{
    public class Branch
    {
        public int Id { get; set; }

        [Required]
        public string? BranchName { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public int CreatedBy { get; set; }
    }
}
