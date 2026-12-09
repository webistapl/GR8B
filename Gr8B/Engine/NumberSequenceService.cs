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
        
        public async Task<string> GetNextNumberAsync(string code, string companyId, long userId)
        {
            using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

            try
            {
                var sequence = await _context.NumberSequences
                    .Where(x => x.Code == code && x.CompanyId == companyId)
                    .FirstOrDefaultAsync();

                if (sequence == null)
                    throw new Exception($"Nie znaleziono numeratora dla: {code}, firma: {companyId}");

                // Reset jeśli wymagany
                if (sequence.ResetAnnually && sequence.LastReset.Year != DateTime.UtcNow.Year)
                {
                    sequence.NextNumber = 1;
                    sequence.LastReset = DateTime.UtcNow;
                }

                var currentNumber = sequence.NextNumber;
                sequence.NextNumber += 1;
                sequence.ModifiedDateTime = DateTime.UtcNow;
                sequence.ModifiedBy = userId;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                // Formatowanie
                return sequence.Format
                    .Replace("{yyyy}", DateTime.UtcNow.Year.ToString())
                    .Replace("{yy}", DateTime.UtcNow.ToString("yy"))
                    .Replace("{MM}", DateTime.UtcNow.ToString("MM"))
                    .Replace("{dd}", DateTime.UtcNow.ToString("dd"))
                    .Replace("{MMdd}", DateTime.UtcNow.ToString("MMdd"))
                    .Replace("{yyyyMMdd}", DateTime.UtcNow.ToString("yyyyMMdd"))
                    .Replace("{####}", currentNumber.ToString("D4"))
                    .Replace("{###}", currentNumber.ToString("D3"));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                throw ex;
            }
        }

        public Task<string> GetNextNumberAsync(string sequenceType)
        {
            throw new NotImplementedException();
        }
    }

}
