using System.Net.Http.Json;

namespace CreditLedger.UI.Services;

public sealed class LedgerApiClient(HttpClient http) : ILedgerApiClient
{
    public Task<BalanceDto?> GetBalanceAsync(string customerId, CancellationToken cancellationToken) =>
        http.GetFromJsonAsync<BalanceDto>(
            $"ledger/customers/{Uri.EscapeDataString(customerId)}/balance", cancellationToken);

    public async Task<IReadOnlyList<AdjustmentDto>> GetAdjustmentsAsync(string customerId, CancellationToken cancellationToken) =>
        await http.GetFromJsonAsync<List<AdjustmentDto>>(
            $"ledger/customers/{Uri.EscapeDataString(customerId)}/adjustments", cancellationToken)
        ?? [];
}
