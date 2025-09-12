using System.ComponentModel.DataAnnotations;

namespace LMS_WEB_APP.Models
{
    public class Module
    {
        public int Id { get; set; }

        [Required]
        public string? ModuleName { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public int CreatedBy { get; set; }

        // Navigation property
        public virtual ICollection<SubModule> SubModules { get; set; } = new List<SubModule>();
    }

}
