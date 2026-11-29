using CreditLedger.Core.Domain;

namespace CreditLedger.Core.Abstractions;

public interface IAdjustmentReader
{
    Task<IReadOnlyList<Adjustment>> GetByCustomerAsync(
        string customerId,
        CancellationToken cancellationToken = default);

    Task<decimal> GetBalanceAsync(
        string customerId,
        DateTimeOffset asOf,
        CancellationToken cancellationToken = default);
}