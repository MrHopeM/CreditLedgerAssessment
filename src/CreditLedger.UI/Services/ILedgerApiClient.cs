namespace CreditLedger.UI.Services;

// Read-only view of the ledger API: the viewer cannot write (Interface Segregation),
// and the controller depends on this abstraction, not on HttpClient (Dependency Inversion).
public interface ILedgerApiClient
{
    Task<BalanceDto?> GetBalanceAsync(string customerId, CancellationToken cancellationToken);

    Task<IReadOnlyList<AdjustmentDto>> GetAdjustmentsAsync(string customerId, CancellationToken cancellationToken);
}
