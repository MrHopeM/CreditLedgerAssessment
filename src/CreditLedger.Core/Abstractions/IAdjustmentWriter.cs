using CreditLedger.Core.Domain;

namespace CreditLedger.Core.Abstractions;

public interface IAdjustmentWriter
{
    Task<PersistAdjustmentResult> TryAddAsync(
        Adjustment adjustment,
        CancellationToken cancellationToken = default);
}