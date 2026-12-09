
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

            // Przykładowa konfiguracja – opcjonalna:
            builder.Entity<ApplicationUser>(entity =>
            {
                entity.ToTable("AspNetUsers"); // można pominąć, jeśli trzymasz domyślne nazwy
            });
        }
    }
}
