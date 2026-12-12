using Microsoft.AspNetCore.Authorization;

namespace Gr8B.Security;

/// <summary>
/// Nazwy ról i polityk autoryzacji. Rola Admin jest kanoniczną rolą przejściową;
/// docelowy model praw jest osobną story (patrz rejestr rozstrzygnięć przeglądu).
/// </summary>
public static class AuthorizationPolicies
{
    public const string AdminRole = "Admin";

    /// <summary>Zarządzanie kontami i rolami.</summary>
    public const string UserAdministration = "UserAdministration";

    /// <summary>Diagnostyka systemowa (logi).</summary>
    public const string SystemAdministration = "SystemAdministration";

    public static readonly string[] BusinessRoles = { "Sprzedaż", "Zakupy", "Magazyn" };

    public static void Configure(AuthorizationOptions options)
    {
        // Domyślnie każda akcja wymaga zalogowania; wyjątki muszą być jawne ([AllowAnonymous]).
        options.FallbackPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .Build();

        options.AddPolicy(UserAdministration, p => p.RequireAuthenticatedUser().RequireRole(AdminRole));
        options.AddPolicy(SystemAdministration, p => p.RequireAuthenticatedUser().RequireRole(AdminRole));
    }
}
