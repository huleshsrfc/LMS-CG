using Microsoft.EntityFrameworkCore;
using LMS_WEB_APP.Models;

namespace LMS_WEB_APP.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; }

        public DbSet<Branch> Branches { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Module> Modules { get; set; }
        public DbSet<SubModule> SubModules { get; set; }

        public DbSet<RoleModulePermission> RoleModulePermissions { get; set; }
        public DbSet<UserModulePermission> UserModulePermissions { get; set; }
        public DbSet<RoleSubModulePermission> RoleSubModulePermissions { get; set; }
        public DbSet<UserSubModulePermission> UserSubModulePermissions { get; set; }

        public DbSet<RolePermission> RolePermissions { get; set; }
        public DbSet<UserPermission> UserPermissions { get; set; }
        public DbSet<Members> Members { get; set; }

        public DbSet<LoanDetails> LoanDetails { get; set; }

        public DbSet<Deposit> Deposits { get; set; }

        public DbSet<Ledger> Ledgers { get; set; }

        public DbSet<LoanAdjustment> LoanAdjustments { get; set; }

        public DbSet<LoanAdjustmentDetail> LoanAdjustmentDetails { get; set; }
    
    }
}