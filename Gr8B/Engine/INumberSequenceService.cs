namespace Gr8B.Engine
{
    public interface INumberSequenceService
    {
        Task<string> GetNextNumberAsync(string sequenceType);
    }
}
