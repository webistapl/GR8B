using System.Security.Claims;

namespace Gr8B.Engine
{
    public class UserContextService : IUserContextService
    {
        // Jawny kontekst przepływa z wykonaniem asynchronicznym (zadanie w tle, test); nie zależy od HttpContext.
        private static readonly AsyncLocal<Scope?> Ambient = new();

        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IEmployeeLinkStore _employees;
        private (string AccountId, long? EmployeeRecId)? _resolved;

        public UserContextService(IHttpContextAccessor httpContextAccessor, IEmployeeLinkStore employees)
        {
            _httpContextAccessor = httpContextAccessor;
            _employees = employees;
        }

        public Actor? Current => Ambient.Value?.Actor ?? FromRequest();

        public Actor RequireActor()
            => Current ?? throw new ActorRequirementException("Operacja wymaga zalogowanego konta wykonawcy.");

        public async Task<long?> GetEmployeeRecIdAsync(CancellationToken ct = default)
        {
            var actor = Current;
            if (actor == null)
                return null;

            var scope = Ambient.Value;
            if (scope != null && scope.Actor == actor)
                return scope.EmployeeRecId;

            if (_resolved is { } cached && cached.AccountId == actor.AccountId)
                return cached.EmployeeRecId;

            var ids = await _employees.FindActiveEmployeeIdsAsync(actor.AccountId, ct);
            long? employee = ids.Count == 1 ? ids[0] : null; // brak lub niejednoznaczność = brak powiązania
            _resolved = (actor.AccountId, employee);
            return employee;
        }

        public async Task<long> RequireEmployeeRecIdAsync(CancellationToken ct = default)
        {
            var actor = RequireActor();
            return await GetEmployeeRecIdAsync(ct)
                ?? throw new ActorRequirementException(
                    $"Konto {actor.AccountName ?? actor.AccountId} nie jest jednoznacznie powiązane z pracownikiem. Operacja wymaga pracownika; skontaktuj się z administratorem.");
        }

        public IDisposable BeginScope(Actor actor, long? employeeRecId = null)
        {
            ArgumentNullException.ThrowIfNull(actor);
            if (string.IsNullOrWhiteSpace(actor.AccountId))
                throw new ArgumentException("Wykonawca wymaga identyfikatora konta.", nameof(actor));
            var previous = Ambient.Value;
            Ambient.Value = new Scope(actor, employeeRecId);
            return new Restore(previous);
        }

        private Actor? FromRequest()
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated != true)
                return null;
            var id = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return string.IsNullOrWhiteSpace(id) ? null : new Actor(id, user.Identity.Name);
        }

        private sealed record Scope(Actor Actor, long? EmployeeRecId);

        private sealed class Restore : IDisposable
        {
            private readonly Scope? _previous;
            public Restore(Scope? previous) => _previous = previous;
            public void Dispose() => Ambient.Value = _previous;
        }
    }
}