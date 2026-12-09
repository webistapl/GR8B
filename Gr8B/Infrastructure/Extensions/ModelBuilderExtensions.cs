using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection;
using Gr8B.Infrastructure.Attributes;

namespace Gr8B.Infrastructure.Extensions;

public static class ModelBuilderExtensions
{
    public static void ApplyDefaultRecIdKey(this ModelBuilder modelBuilder)
    {
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            var clrType = entity.ClrType;
            if (clrType == null)
                continue;

            // Nie dotyczy widoków bez klucza (HasNoKey)
            if (entity.FindPrimaryKey() != null)
                continue;

            // Czy typ ma właściwość RecId?
            var recIdProp = clrType.GetProperty("RecId", BindingFlags.Public | BindingFlags.Instance);
            if (recIdProp != null && recIdProp.PropertyType == typeof(long))
            {
                modelBuilder.Entity(clrType).HasKey("RecId");
            }
        }
    }
    public static void IgnoreAppFields(this ModelBuilder modelBuilder)
    {
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            var clrType = entity.ClrType;
            if (clrType == null)
                continue;

            var props = clrType
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => Attribute.IsDefined(p, typeof(EntityAppFieldAttribute)));

            foreach (var prop in props)
            {
                modelBuilder.Entity(clrType).Ignore(prop.Name);
            }
        }
    }
}
