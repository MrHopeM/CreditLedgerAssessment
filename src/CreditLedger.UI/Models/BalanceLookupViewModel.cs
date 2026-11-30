using CreditLedger.UI.Services;

namespace CreditLedger.UI.Models;

public sealed class BalanceLookupViewModel
{
    public string? CustomerId { get; set; }
    public BalanceDto? Balance { get; set; }
    public IReadOnlyList<AdjustmentDto> RecentAdjustments { get; set; } = [];
    public string? ErrorMessage { get; set; }
}
