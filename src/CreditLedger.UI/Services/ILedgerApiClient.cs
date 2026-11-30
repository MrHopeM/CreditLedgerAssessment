namespace CreditLedger.UI.Services;

public interface ILedgerApiClient
{
    Task<BalanceDto?> GetBalanceAsync(string customerId, CancellationToken cancellationToken);

    Task<IReadOnlyList<AdjustmentDto>> GetAdjustmentsAsync(string customerId, CancellationToken cancellationToken);
}
