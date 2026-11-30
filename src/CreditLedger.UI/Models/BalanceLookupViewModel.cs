using CreditLedger.UI.Services;

namespace CreditLedger.UI.Models;

// Everything the page needs; the view only displays it.
public sealed class BalanceLookupViewModel
{
    public string? CustomerId { get; set; }
    public BalanceDto? Balance { get; set; }
    public IReadOnlyList<AdjustmentDto> RecentAdjustments { get; set; } = [];
    public string? ErrorMessage { get; set; }
}
