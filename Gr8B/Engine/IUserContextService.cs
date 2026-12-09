namespace Gr8B.Engine
{
    public interface IUserContextService
    {
        Task<long?> GetEmployeeRecIdAsync();
        string? GetEmail();
    }
}
