using CreditLedger.Core.Abstractions;
using CreditLedger.Core.Domain;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CreditLedger.Infrastructure.Persistence;

public class SqlAdjustmentRepository(LedgerDbContext dbContext)
:IAdjustmentWriter, IAdjustmentReader
{
    private const int SqlUniqueIndexViolation = 2601;
    private const int SqlUniqueConstraintViolation = 2627;

    public async Task<PersistAdjustmentResult> TryAddAsync(
        Adjustment adjustment,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(adjustment);

        var existing = await dbContext.Adjustments
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ExternalAdjustmentId == adjustment.ExternalAdjustmentId, cancellationToken);

        if (existing is not null)
            return new PersistAdjustmentResult.AlreadyExists(existing);

        await dbContext.Adjustments.AddAsync(adjustment, cancellationToken);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return new PersistAdjustmentResult.Created(adjustment);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            dbContext.Entry(adjustment).State = EntityState.Detached;

            var winner = await dbContext.Adjustments
                .AsNoTracking()
                .SingleAsync(x => x.ExternalAdjustmentId == adjustment.ExternalAdjustmentId, cancellationToken);
            
            return new PersistAdjustmentResult.AlreadyExists(winner);
        }
    }

    public async Task<IReadOnlyList<Adjustment>> GetByCustomerAsync(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Adjustments
            .AsNoTracking()
            .Where(x => x.CustomerId == customerId)
            .OrderByDescending(x => x.OccurredAt)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<decimal> GetBalanceAsync(
        string customerId,
        DateTimeOffset asOf,
        CancellationToken cancellationToken = default)
    {
        var asOfUtc = asOf.ToUniversalTime();

        var sum = await dbContext.Adjustments
            .AsNoTracking()
            .Where(x => x.CustomerId == customerId && x.OccurredAt <= asOfUtc)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken);

        var total = sum ?? 0.00m;
        return total == 0m ? 0.00m : decimal.Round(total, 2);
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException ex) =>
        ex.InnerException is SqlException sqlEx &&
        (sqlEx.Number == SqlUniqueIndexViolation || sqlEx.Number == SqlUniqueConstraintViolation);
}