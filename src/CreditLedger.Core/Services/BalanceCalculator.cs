using CreditLedger.Core.Domain;

namespace CreditLedger.Core.Services;

public static class BalanceCalculator
{
    public static decimal AmountBalanceCalculator(IEnumerable<Adjustment> adjustments, DateTimeOffset asOf)
    {
        ArgumentNullException.ThrowIfNull(adjustments);

        var asOfUtc = asOf.ToUniversalTime();

        var total = adjustments
            .Where(a => a.OccurredAt <= asOfUtc)
            .Sum(a => a.Amount);
        
        return total == 0m ? 0.00m : decimal.Round(total, 2);
    }
}