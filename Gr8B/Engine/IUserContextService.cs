namespace Gr8B.Engine
{
    /// <summary>
    /// Konto wykonujące operację: identyfikator Identity jest tekstem (np. GUID) i nigdy nie jest
    /// parsowany do RecId. Pracownik (Employee.RecId) jest odrębnym, opcjonalnym powiązaniem.
    /// </summary>
    public sealed record Actor(string AccountId, string? AccountName);

    /// <summary>Brak konta albo powiązania z pracownikiem tam, gdzie operacja go wymaga. Wynik: czytelna odmowa (403).</summary>
    public sealed class ActorRequirementException : Exception
    {
        public ActorRequirementException(string message) : base(message) { }
    }

    /// <summary>
    /// Wspólny kontrakt wykonawcy operacji (TSK-003): kontrolery, serwisy, audyt zapisu i zadania w tle
    /// pytają o tego samego wykonawcę. Zadanie bez żądania HTTP ustawia go jawnie przez <see cref="BeginScope"/>.
    /// Nie ma wartości zastępczych: brak konta lub pracownika to wyjątek, nie 0, 11 ani 666.
    /// </summary>
    public interface IUserContextService
    {
        /// <summary>Konto z jawnego zakresu lub z zalogowanego żądania; null, gdy brak. Bez dostępu do bazy.</summary>
        Actor? Current { get; }

        /// <summary>RecId pracownika powiązanego z kontem; null, gdy brak konta lub brak jednoznacznego powiązania.</summary>
        Task<long?> GetEmployeeRecIdAsync(CancellationToken ct = default);

        /// <exception cref="ActorRequirementException">Brak konta wykonawcy.</exception>
        Actor RequireActor();

        /// <exception cref="ActorRequirementException">Brak konta lub brak jednoznacznego powiązania z pracownikiem.</exception>
        Task<long> RequireEmployeeRecIdAsync(CancellationToken ct = default);

        /// <summary>Jawny kontekst wykonawcy poza żądaniem HTTP (zadanie w tle, polecenie, test). Zwolnienie przywraca poprzedni.</summary>
        IDisposable BeginScope(Actor actor, long? employeeRecId = null);
    }
}