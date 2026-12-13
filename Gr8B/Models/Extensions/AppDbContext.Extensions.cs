using Gr8B.Infrastructure.Attributes;
using Gr8B.Infrastructure.Extensions;
using Gr8B.Engine;
using Gr8B.Models.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gr8B.Models;

public partial class AppDbContext
{
    [EntityAppField]
    public string? AppNote { get; set; }

    private readonly IUserContextService? _userContext;


    public class CrmActivityTableMapping : IEntityTypeConfiguration<CrmActivityTable>
    {
        public void Configure(EntityTypeBuilder<CrmActivityTable> builder)
        {
            builder.HasOne(a => a.Owner)
                   .WithMany()
                   .HasForeignKey(a => a.OwnerId)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {

        modelBuilder.IgnoreAppFields();
        modelBuilder.ApplyConfiguration(new CrmActivityTableMapping());

 
        modelBuilder.Entity<SalesQuotationTable>()
    .HasOne(s => s.CreatedByNavigation)
    .WithMany()
    .HasForeignKey(s => s.CreatedBy)
    .HasConstraintName("FK_SalesQuotation_CreatedBy");

        modelBuilder.Entity<SalesQuotationTable>()
            .HasOne(s => s.ModifiedByNavigation)
            .WithMany()
            .HasForeignKey(s => s.ModifiedBy)
            .HasConstraintName("FK_SalesQuotation_ModifiedBy");
    }

    public AppDbContext(DbContextOptions<AppDbContext> options, IUserContextService userContext)
    : base(options)
    {
        _userContext = userContext;
    }


    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        StampAuditInfoAsync(default).GetAwaiter().GetResult();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        await StampAuditInfoAsync(cancellationToken);
        return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>
    /// Autor to pracownik (RecId) powiązany z kontem wykonawcy z IUserContextService, także poza żądaniem HTTP
    /// (jawny zakres zadania). Zapis audytowany bez wykonawcy lub bez powiązania z pracownikiem jest odrzucany;
    /// nie ma wartości zastępczych. Edycja nie zmienia daty ani autora utworzenia, nawet gdy przyszły z formularza.
    /// </summary>
    private async Task StampAuditInfoAsync(CancellationToken ct)
    {
        var entries = ChangeTracker.Entries<IAuditableEntity>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified).ToList();
        if (entries.Count == 0)
            return;
        if (_userContext == null)
            throw new ActorRequirementException("Zapis audytowany wymaga kontekstu wykonawcy.");

        var accountId = _userContext.RequireActor().AccountId;
        var employee = await _userContext.RequireEmployeeRecIdAsync(ct);
        var now = DateTime.UtcNow;
        foreach (var entry in entries)
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedDateTime = now;
                entry.Entity.CreatedBy = employee;
                entry.Entity.CreatedByAccountId = accountId;
            }
            else
            {
                entry.Property(e => e.CreatedDateTime).IsModified = false;
                entry.Property(e => e.CreatedBy).IsModified = false;
                entry.Property(e => e.CreatedByAccountId).IsModified = false;
                entry.Entity.ModifiedDateTime = now;
                entry.Entity.ModifiedBy = employee;
                entry.Entity.ModifiedByAccountId = accountId;
            }
        }
    }
}