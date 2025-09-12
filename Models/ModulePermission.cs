using System.ComponentModel.DataAnnotations;

namespace LMS_WEB_APP.Models
{
    public class RoleModulePermission
    {
        [Key]
        public int Id { get; set; }
        public int RoleId { get; set; }
        public int ModuleId { get; set; }
        public bool CanRead { get; set; }
        public bool CanWrite { get; set; }

        public Role? Role { get; set; }

        public Module? Module { get; set; }

        public SubModule? SubModule { get; set; }

    }

    public class RoleSubModulePermission
    {
        [Key]
        public int Id { get; set; }
        public int RoleId { get; set; }
        public int SubModuleId { get; set; }
        public bool CanRead { get; set; }
        public bool CanWrite { get; set; }
    }

    public class UserModulePermission
    {
        [Key]
        public int Id { get; set; }
        public int UserId { get; set; }
        public int ModuleId { get; set; }
        public bool CanRead { get; set; }
        public bool CanWrite { get; set; }
    }
    
    public class UserSubModulePermission
    {
        [Key]
        public int Id { get; set; }
        public int UserId { get; set; }
        public int SubModuleId { get; set; }
        public bool CanRead { get; set; }
        public bool CanWrite { get; set; }
    }
}