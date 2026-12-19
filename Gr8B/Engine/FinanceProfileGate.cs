namespace Gr8B.Engine;

/// <summary>
/// Bramka zatwierdzonego profilu finansowego (US-032 / P06): wydanie wersji oferty, potwierdzenie zamówienia, zatwierdzenie
/// rozliczenia i eksport są odrzucane po stronie serwera, dopóki profil walut i zaokrągleń nie jest zatwierdzony przez
/// właściciela procesu. Zatwierdzanie profilu jest osobnym zadaniem (#116); do tego czasu bramka domyślnie odmawia.
/// </summary>
public interface IFinanceProfileGate
{
    /// <summary>Zwraca komunikat odmowy albo null, gdy operacja może przejść.</summary>
    Task<string?> RejectionAsync(string dataAreaId, CancellationToken ct = default);

    /// <summary>
    /// Wersja profilu, na której przechodzi operacja; utrwalana w migawce dokumentu (np. wydanej wersji oferty).
    /// Do zatwierdzenia P06 jedyną otwartą ścieżką jest profil testowy.
    /// </summary>
    string ProfileVersion => Pricing.CalculationProfiles.TestPlnHalfUp.Version;
}

/// <summary>
/// Odmawia zawsze, z jednym świadomym wyjątkiem: w środowisku Development/Testing konfiguracja
/// <c>Finance:TestProfileEnabled=true</c> otwiera bramkę dla profilu testowego. W produkcji ustawienie jest ignorowane.
/// Profil testowy nie uprawnia do wydania dokumentów poza środowiskiem deweloperskim.
/// </summary>
public sealed class ConfigurationFinanceProfileGate : IFinanceProfileGate
{
    public const string NotApproved = "Profil finansowy (waluty, kursy, zaokrąglenia) nie jest zatwierdzony przez właściciela procesu (US-032). Operacja jest zablokowana.";

    private readonly bool _open;

    public ConfigurationFinanceProfileGate(IConfiguration configuration, IHostEnvironment environment)
        => _open = (environment.IsDevelopment() || environment.EnvironmentName == "Testing")
                   && configuration.GetValue<bool>("Finance:TestProfileEnabled");

    public Task<string?> RejectionAsync(string dataAreaId, CancellationToken ct = default)
        => Task.FromResult<string?>(_open ? null : NotApproved);
}

/// <summary>Bramka bez konfiguracji: zawsze odmawia (wartość domyślna poza kontenerem DI).</summary>
public sealed class ClosedFinanceProfileGate : IFinanceProfileGate
{
    public Task<string?> RejectionAsync(string dataAreaId, CancellationToken ct = default)
        => Task.FromResult<string?>(ConfigurationFinanceProfileGate.NotApproved);
}
