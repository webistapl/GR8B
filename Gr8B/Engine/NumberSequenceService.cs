using System.Transactions;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Engine
{
    /// <summary>
    /// Nadawanie numerów (TSK-013/TSK-014). Rezerwacja numeru jest niezależna od wywołującego: własne połączenie i własna,
    /// krótka transakcja, poza ambient <see cref="TransactionScope"/> i bez udziału kontekstu EF wywołującego (jego tracker,
    /// niezapisane zmiany ani transakcja nie są dotykane, a licznik jest zawsze świeży z bazy). Jedna instrukcja
    /// UPDATE ... RETURNING blokuje wiersz numeratora, więc równoległe żądania tej samej spółki i kodu ustawiają się w kolejkę
    /// (bez konfliktów serializacji), a numeratory różnych spółek się nie blokują. Numer zużyty przez dokument, którego zapis
    /// się nie uda, albo przez żądanie z utraconą odpowiedzią pozostaje zużyty: luka jest jawnie dopuszczona, a ponowienie
    /// żądania dostaje kolejny numer.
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
            var connectionString = _context.Database.GetConnectionString()
                ?? throw new NumberSequenceException("Brak połączenia z bazą dla numeracji.");
            var entity = _context.Model.FindEntityType(typeof(NumberSequence))!;
            var table = $"\"{entity.GetSchema()}\".\"{entity.GetTableName()}\"";

            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    return await ReserveAsync(connectionString, table, code, dataAreaId, employeeRecId, attempt, ct);
                }
                catch (Exception ex) when (IsTransient(ex) && attempt < MaxAttempts)
                {
                    // Cała rezerwacja (własna transakcja) jest bezpiecznie powtarzalna; stan wywołującego nie jest dotykany.
                    await Task.Delay(Random.Shared.Next(5, 25) * attempt, ct);
                }
            }
        }

        public static bool IsTransient(Exception ex)
        {
            var pg = ex as PostgresException ?? ex.InnerException as PostgresException;
            return pg is { SqlState: PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected };
        }

        /// <summary>Punkt wstrzykiwania błędów w testach: wywoływany po UPDATE, przed zatwierdzeniem transakcji numeru.</summary>
        protected virtual Task BeforeCommitAsync(int attempt, CancellationToken ct) => Task.CompletedTask;

        private async Task<string> ReserveAsync(string connectionString, string table, string code, string dataAreaId, long employeeRecId, int attempt, CancellationToken ct)
        {
            // Suppress: połączenie numeratora nie dołącza do ambient transakcji dokumentu (np. TransactionScope serwisu faktury).
            using var suppress = new TransactionScope(TransactionScopeOption.Suppress, TransactionScopeAsyncFlowOption.Enabled);
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(ct);
            await using var transaction = await connection.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, ct);

            // Jedna instrukcja: blokuje wiersz, resetuje licznik na początku nowego roku i zwraca zużyty numer oraz format.
            var now = DateTime.UtcNow; // jedna chwila dla resetu i formatowania, także na granicy roku
            await using var command = new NpgsqlCommand($@"
UPDATE {table} SET
  ""NextNumber"" = CASE WHEN ""ResetAnnually"" AND date_part('year', ""LastReset"" AT TIME ZONE 'UTC') <> @year THEN 2 ELSE ""NextNumber"" + 1 END,
  ""LastReset"" = CASE WHEN ""ResetAnnually"" AND date_part('year', ""LastReset"" AT TIME ZONE 'UTC') <> @year THEN @now ELSE ""LastReset"" END,
  ""ModifiedDateTime"" = @now, ""ModifiedBy"" = @employee
WHERE ""Code"" = @code AND ""DataAreaId"" = @company
RETURNING ""NextNumber"" - 1, ""Format"", ""ResetAnnually""", connection, transaction);
            command.Parameters.AddWithValue("year", now.Year);
            command.Parameters.AddWithValue("now", now);
            command.Parameters.AddWithValue("employee", employeeRecId);
            command.Parameters.AddWithValue("code", code);
            command.Parameters.AddWithValue("company", dataAreaId);

            int number;
            string format;
            await using (var reader = await command.ExecuteReaderAsync(ct))
            {
                if (!await reader.ReadAsync(ct))
                    throw new NumberSequenceException($"Nie skonfigurowano numeratora {code} dla spółki {dataAreaId}.");
                number = reader.GetInt32(0);
                format = reader.GetString(1);
                // Niepoprawna konfiguracja: transakcja jest wycofywana przy zwolnieniu, licznik się nie zmienia.
                NumberSequenceFormat.Validate(format, reader.GetBoolean(2));
            }

            await BeforeCommitAsync(attempt, ct);
            await transaction.CommitAsync(ct);
            return NumberSequenceFormat.Render(format, number, now);
        }
    }
}