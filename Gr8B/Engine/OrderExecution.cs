namespace Gr8B.Engine;

/// <summary>Kody stanów zamówienia, na które powołuje się logika procesu (kody są stabilne, RecId słownika nie).</summary>
public static class OrderStatusCodes
{
    public const string Confirmed = "CONFIRMED";

    /// <summary>Potwierdzone zamówienie otwarte do zmiany warunków; nowa wersja powstaje dopiero przy ponownym potwierdzeniu.</summary>
    public const string Revision = "REVISION";
}

/// <summary>
/// Zaakceptowane wykonanie pozycji zamówienia (dziennik realizacji, TSK-031). Zmiany potwierdzonych warunków i anulowanie reszty
/// nie mogą zejść poniżej wykonania. Do czasu dzienników realizacji domyślna implementacja zwraca 0.
/// </summary>
public interface IOrderExecutionReader
{
    /// <summary>Zaakceptowana netto (po odwróceniach) ilość dla każdej z pozycji; brak wpisu oznacza 0.</summary>
    Task<IReadOnlyDictionary<long, decimal>> AcceptedQtyAsync(IReadOnlyCollection<long> orderLineIds, CancellationToken ct = default);
}

public sealed class NoExecutionReader : IOrderExecutionReader
{
    public Task<IReadOnlyDictionary<long, decimal>> AcceptedQtyAsync(IReadOnlyCollection<long> orderLineIds, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyDictionary<long, decimal>>(new Dictionary<long, decimal>());
}
