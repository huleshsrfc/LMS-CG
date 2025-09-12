
using System.ComponentModel.DataAnnotations;

namespace LMS_WEB_APP.Models
{
    public class UserPermission
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int ModuleId { get; set; }
        public int? SubModuleId { get; set; }
        public bool CanRead { get; set; }
        public bool CanWrite { get; set; }

        public User User { get; set; }
        public Module Module { get; set; }
        public SubModule SubModule { get; set; }
    }

    public class UserPermissionsViewModel
    {
        public string UserId { get; set; }
        public string UserName { get; set; }
        public List<ModulePermissionViewModel> Modules { get; set; } = new();
    }
}