using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Engine
{
    /// <summary>
    /// Nadawanie numerów (TSK-013/TSK-014). Numer jest zużywany we własnej, krótkiej transakcji: wiersz numeratora jest
    /// blokowany (FOR UPDATE), więc równoległe żądania ustawiają się w kolejkę zamiast zderzać się w serializacji.
    /// Transakcja numeru jest niezależna od zapisu dokumentu: jeśli zapis dokumentu się nie uda albo odpowiedź zginie,
    /// numer pozostaje zużyty (luka w numeracji jest jawnie dopuszczona), a ponowienie żądania dostaje kolejny numer.
    /// </summary>
    public class NumberSequenceService : INumberSequenceService
    {
        /// <summary>Liczba prób przy chwilowych błędach PostgreSQL (serializacja 40001, zakleszczenie 40P01).</summary>
        public const int MaxAttempts = 5;

        private readonly AppDbContext _context;

        public NumberSequenceService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<string> GetNextNumberAsync(string code, string dataAreaId, long employeeRecId, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(code))
                throw new NumberSequenceException("Kod numeratora jest wymagany.");
            if (string.IsNullOrWhiteSpace(dataAreaId))
                throw new NumberSequenceException("Numeracja wymaga kodu spółki; nie ma spółki zastępczej.");
            // Ponowienie ma sens tylko dla całej transakcji numeru; w cudzej transakcji nie da się go bezpiecznie powtórzyć.
            if (_context.Database.CurrentTransaction != null)
                throw new NumberSequenceException("Numer musi być nadany we własnej transakcji, nie wewnątrz transakcji dokumentu.");

            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    return await IssueAsync(code, dataAreaId, employeeRecId, ct);
                }
                catch (Exception ex) when (IsTransient(ex) && attempt < MaxAttempts)
                {
                    _context.ChangeTracker.Clear();
                    await Task.Delay(Random.Shared.Next(5, 25) * attempt, ct);
                }
            }
        }

        public static bool IsTransient(Exception ex)
        {
            var pg = ex as PostgresException ?? ex.InnerException as PostgresException;
            return pg is { SqlState: PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected };
        }

        private async Task<string> IssueAsync(string code, string dataAreaId, long employeeRecId, CancellationToken ct)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, ct);
            try
            {
                var entity = _context.Model.FindEntityType(typeof(NumberSequence))!;
                var table = $"\"{entity.GetSchema()}\".\"{entity.GetTableName()}\"";
                // Surowy SELECT ... FOR UPDATE bez dalszej kompozycji LINQ, żeby blokada trafiła dokładnie na wiersz numeratora.
                var rows = await _context.NumberSequences
                    .FromSqlRaw($"SELECT * FROM {table} WHERE \"Code\" = {{0}} AND \"DataAreaId\" = {{1}} FOR UPDATE", code, dataAreaId)
                    .ToListAsync(ct);
                var sequence = rows.SingleOrDefault()
                    ?? throw new NumberSequenceException($"Nie skonfigurowano numeratora {code} dla spółki {dataAreaId}.");
                NumberSequenceFormat.Validate(sequence.Format, sequence.ResetAnnually);

                var now = DateTime.UtcNow; // jedna chwila dla resetu i formatowania, także na granicy roku
                if (sequence.ResetAnnually && sequence.LastReset.Year != now.Year)
                {
                    sequence.NextNumber = 1;
                    sequence.LastReset = now;
                }

                var current = sequence.NextNumber;
                sequence.NextNumber += 1;
                sequence.ModifiedDateTime = now;
                sequence.ModifiedBy = employeeRecId;

                await _context.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
                return NumberSequenceFormat.Render(sequence.Format, current, now);
            }
            catch
            {
                await transaction.RollbackAsync(CancellationToken.None);
                throw;
            }
        }
    }
}