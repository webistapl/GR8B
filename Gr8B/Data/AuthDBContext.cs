
    using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore;
    using global::Gr8B.Models;
using Gr8B.Models.Identity;

namespace Gr8B.Data
{

    public class AuthDbContext : IdentityDbContext<ApplicationUser>
    {
        public AuthDbContext(DbContextOptions<AuthDbContext> options)
            : base(options)
        { }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.HasDefaultSchema("auth");
            builder.Entity<ApplicationUser>().Ignore(u => u.Employee);
            builder.Entity<ApplicationUser>().Ignore(u => u.EmployeeId);
            foreach (var entity in builder.Model.GetEntityTypes().Where(e => e.ClrType.Namespace == "Gr8B.Models").ToList())
                builder.Ignore(entity.ClrType);

            // Przykładowa konfiguracja – opcjonalna:
            builder.Entity<ApplicationUser>(entity =>
            {
                entity.ToTable("AspNetUsers"); // można pominąć, jeśli trzymasz domyślne nazwy
            });
        }
    }
}
