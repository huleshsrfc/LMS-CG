using System;
using System.ComponentModel.DataAnnotations;

namespace LMS_WEB_APP.Models
{
    public class SubModule
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string SubModuleName { get; set; }

        [Required]
        public int ModuleId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation property
        public virtual Module? Module { get; set; }
    }

}
