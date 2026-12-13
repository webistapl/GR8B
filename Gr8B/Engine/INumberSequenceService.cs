namespace Gr8B.Engine
{
    /// <summary>
    /// Jedyny kontrakt numeracji dokumentów (TSK-013). Numeratorem jest para (spółka, kod); nie ma spółki ani numeratora
    /// zastępczego, a brak lub niepoprawna konfiguracja kończy się <see cref="NumberSequenceException"/>.
    /// </summary>
    public interface INumberSequenceService
    {
        /// <param name="code">Kod numeratora, np. PRJ lub SQ.</param>
        /// <param name="dataAreaId">Kod zweryfikowanej spółki dokumentu (nigdy stała).</param>
        /// <param name="employeeRecId">RecId pracownika zapisywany jako autor zmiany numeratora.</param>
        Task<string> GetNextNumberAsync(string code, string dataAreaId, long employeeRecId, CancellationToken ct = default);
    }
}