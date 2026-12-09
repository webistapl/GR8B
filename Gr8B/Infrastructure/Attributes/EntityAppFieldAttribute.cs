using System;

namespace Gr8B.Infrastructure.Attributes;

/// <summary>
/// Oznacza, że pole nie powinno być mapowane przez EF Core.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class EntityAppFieldAttribute : Attribute
{
}
