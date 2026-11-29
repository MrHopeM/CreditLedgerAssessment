using CreditLedger.Core.Domain;
using CreditLedger.Core.Services;

namespace CreditLedger.UnitTests.Services;

public class BalanceCalculatorTests
{
    // A fixed "now" so results never depend on the real clock.
    private static readonly DateTimeOffset AsOf = new(2026, 11, 12, 12, 0, 0, TimeSpan.Zero);

    // Builds a valid adjustment; each test only states the amount and when it happened.
    private static Adjustment Adj(decimal amount, DateTimeOffset occurredAt) =>
        Adjustment.Create(
            externalAdjustmentId: $"adj-{Guid.NewGuid():N}",
            customerId: "C00123",
            amount: amount,
            reason: "Test",
            occurredAt: occurredAt,
            notes: null,
            createdAt: AsOf);

    // Required by the brief: a mix of positive and negative adjustments.
    // 50.00 - 20.25 + 100.00 - 4.25 = 125.50
    [Fact]
    public void Calculate_MixedPositiveAndNegative_ReturnsNetBalance()
    {
        var adjustments = new[]
        {
            Adj(50.00m, AsOf.AddHours(-4)),
            Adj(-20.25m, AsOf.AddHours(-3)),
            Adj(100.00m, AsOf.AddHours(-2)),
            Adj(-4.25m, AsOf.AddHours(-1)),
        };

        var balance = BalanceCalculator.AmountBalanceCalculator(adjustments, AsOf);

        Assert.Equal(125.50m, balance);
    }

    // Required by the brief: out-of-order occurredAt values give the same result.
    [Fact]
    public void Calculate_OutOfOrderOccurredAt_ReturnsSameBalance()
    {
        var adjustments = new[]
        {
            Adj(100.00m, AsOf.AddHours(-2)),
            Adj(-4.25m, AsOf.AddHours(-1)),
            Adj(50.00m, AsOf.AddHours(-4)),
            Adj(-20.25m, AsOf.AddHours(-3)),
        };

        var balance = BalanceCalculator.AmountBalanceCalculator(adjustments, AsOf);

        Assert.Equal(125.50m, balance);
    }

    // Required by the brief: empty history means a zero balance.
    [Fact]
    public void Calculate_EmptyHistory_ReturnsZero()
    {
        var balance = BalanceCalculator.AmountBalanceCalculator(Array.Empty<Adjustment>(), AsOf);

        Assert.Equal(0.00m, balance);
    }

    // "Do not lose cents": 0.10 + 0.20 is exactly 0.30 with decimal (not with double).
    [Fact]
    public void Calculate_SmallAmounts_KeepsCentsExact()
    {
        var adjustments = new[] { Adj(0.10m, AsOf.AddHours(-2)), Adj(0.20m, AsOf.AddHours(-1)) };

        var balance = BalanceCalculator.AmountBalanceCalculator(adjustments, AsOf);

        Assert.Equal(0.30m, balance);
    }

    // The brief allows negative balances.
    [Fact]
    public void Calculate_MoreDebitsThanCredits_ReturnsNegativeBalance()
    {
        var adjustments = new[] { Adj(25.00m, AsOf.AddHours(-2)), Adj(-100.00m, AsOf.AddHours(-1)) };

        var balance = BalanceCalculator.AmountBalanceCalculator(adjustments, AsOf);

        Assert.Equal(-75.00m, balance);
    }

    // "As of now": an entry that happens after asOf is not counted yet.
    [Fact]
    public void Calculate_EntryAfterAsOf_IsExcluded()
    {
        var adjustments = new[] { Adj(50.00m, AsOf.AddHours(-1)), Adj(999.00m, AsOf.AddMinutes(1)) };

        var balance = BalanceCalculator.AmountBalanceCalculator(adjustments, AsOf);

        Assert.Equal(50.00m, balance);
    }

    // An entry exactly at asOf has happened, so it counts (boundary of the <= filter).
    [Fact]
    public void Calculate_EntryExactlyAtAsOf_IsIncluded()
    {
        var adjustments = new[] { Adj(10.00m, AsOf) };

        var balance = BalanceCalculator.AmountBalanceCalculator(adjustments, AsOf);

        Assert.Equal(10.00m, balance);
    }

    // Offsets compare as instants: 13:30 at +02:00 is 11:30 UTC, before asOf (12:00 UTC).
    [Fact]
    public void Calculate_EntryWithOffset_IsComparedInUtc()
    {
        var adjustments = new[] { Adj(40.00m, new DateTimeOffset(2026, 11, 12, 13, 30, 0, TimeSpan.FromHours(2))) };

        var balance = BalanceCalculator.AmountBalanceCalculator(adjustments, AsOf);

        Assert.Equal(40.00m, balance);
    }
}
