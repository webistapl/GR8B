namespace Gr8B.Engine;

/// <summary>Ilości jednej pozycji: zamówiona, anulowana (niewykonana reszta) i zaakceptowana netto (wykonanie).</summary>
public sealed record LineProgress(long LineId, decimal Ordered, decimal Cancelled, decimal Accepted)
{
    /// <summary>Otwarta reszta do wykonania; anulowana ilość nie jest ani wykonaniem, ani resztą.</summary>
    public decimal Open => Math.Max(0m, Ordered - Cancelled - Accepted);

    /// <summary>Wykonanie ponad zamówioną i nieanulowaną ilość to błąd danych, który nie może zniknąć w agregacie.</summary>
    public bool OverExecuted => Accepted > Ordered - Cancelled;
}

/// <summary>Stan wykonania zamówienia, odrębny od stanu potwierdzenia.</summary>
public enum ExecutionState
{
    /// <summary>Brak zaakceptowanego wykonania, jest otwarta reszta.</summary>
    NotStarted,
    /// <summary>Część wykonana, część nadal otwarta.</summary>
    Partial,
    /// <summary>Brak otwartej reszty i jest wykonanie (ewentualna anulowana reszta nie jest wykonaniem).</summary>
    Completed,
    /// <summary>Całość anulowana, brak wykonania.</summary>
    CancelledRest
}

public sealed record OrderProgressSummary(decimal Ordered, decimal Cancelled, decimal Accepted, decimal Open, ExecutionState State, bool OverExecuted);

/// <summary>Agregacja ilości zamówienia (TSK-028). Czysta funkcja, bez dostępu do bazy.</summary>
public static class OrderProgress
{
    public static OrderProgressSummary Summarize(IEnumerable<LineProgress> lines)
    {
        var list = lines.ToList();
        var ordered = list.Sum(l => l.Ordered);
        var cancelled = list.Sum(l => l.Cancelled);
        var accepted = list.Sum(l => l.Accepted);
        var open = list.Sum(l => l.Open);
        var state = accepted == 0m
            ? (open == 0m && cancelled > 0m ? ExecutionState.CancelledRest : ExecutionState.NotStarted)
            : open > 0m ? ExecutionState.Partial : ExecutionState.Completed;
        return new(ordered, cancelled, accepted, open, state, list.Any(l => l.OverExecuted));
    }

    public static string Label(ExecutionState state) => state switch
    {
        ExecutionState.NotStarted => "niewykonane",
        ExecutionState.Partial => "wykonane częściowo",
        ExecutionState.Completed => "wykonane",
        _ => "reszta anulowana"
    };
}
