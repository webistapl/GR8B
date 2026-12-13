using Gr8B.Models;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Engine
{
    public class NumberSequenceService : INumberSequenceService
    {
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

            await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
            try
            {
                var sequence = await _context.NumberSequences
                    .SingleOrDefaultAsync(x => x.Code == code && x.DataAreaId == dataAreaId, ct)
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