using System.Net.Http.Json;

namespace CreditLedger.UI.Services;

// Typed HttpClient: IHttpClientFactory manages connections and the base address.
// Non-success responses throw HttpRequestException; the controller turns them into messages.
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
