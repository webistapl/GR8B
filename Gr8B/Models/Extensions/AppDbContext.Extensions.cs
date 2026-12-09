using Gr8B.Infrastructure.Attributes;
using Gr8B.Infrastructure.Extensions;
using Gr8B.Middleware.Gr8B.Middleware;
using Gr8B.Models.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gr8B.Models;

public partial class AppDbContext
{
    [EntityAppField]
    public string? AppNote { get; set; }

    private readonly IHttpContextAccessor? _httpContextAccessor;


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

    public AppDbContext(DbContextOptions<AppDbContext> options, IHttpContextAccessor httpContextAccessor)
    : base(options)
    {
        _httpContextAccessor = httpContextAccessor;
    }


    public override int SaveChanges()
    {
        ApplyAuditInfo();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyAuditInfo();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void ApplyAuditInfo()
    {
        var httpContext = _httpContextAccessor?.HttpContext;
        if (httpContext?.Items["AuditContext"] is not AuditContext audit)
            return;

        foreach (var entry in ChangeTracker.Entries<IAuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedDateTime = audit.Now;
                entry.Entity.CreatedBy = audit.CurrentUserId;
            }

            if (entry.State == EntityState.Modified)
            {
                entry.Entity.ModifiedDateTime = audit.Now;
                entry.Entity.ModifiedBy = audit.CurrentUserId;
            }
        }
    }



}
