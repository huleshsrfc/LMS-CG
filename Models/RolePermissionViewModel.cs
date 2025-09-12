
using System.ComponentModel.DataAnnotations;

namespace LMS_WEB_APP.Models
{
    public class RolePermission
    {
        public int Id { get; set; }

        public int RoleId { get; set; }
        public Role Role { get; set; }

        public int ModuleId { get; set; }
        public Module Module { get; set; }

        public int? SubModuleId { get; set; }
        public SubModule SubModule { get; set; }

        public bool CanRead { get; set; }
        public bool CanWrite { get; set; }
    }

    public class RolePermissionsViewModel
    {
        public int RoleId { get; set; }
        public string RoleName { get; set; }

        public List<ModulePermissionViewModel> Modules { get; set; }
    }


    public class ModulePermissionViewModel
    {
        public int ModuleId { get; set; }
        public string ModuleName { get; set; }

        // ✅ New for module-level permission
        public bool ModuleCanRead { get; set; }
        public bool ModuleCanWrite { get; set; }

        public List<SubModulePermissionViewModel> SubModules { get; set; } = new();
    }

    public class SubModulePermissionViewModel
    {
        public int SubModuleId { get; set; }
        public string SubModuleName { get; set; }

        public bool CanRead { get; set; }
        public bool CanWrite { get; set; }
    }

}