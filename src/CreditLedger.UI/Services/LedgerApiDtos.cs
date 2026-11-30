namespace CreditLedger.UI.Services;

public sealed record BalanceDto(string CustomerId, decimal Balance, DateTimeOffset AsOf);

public sealed record AdjustmentDto(
    long Id,
    string ExternalAdjustmentId,
    string CustomerId,
    decimal Amount,
    string Reason,
    DateTimeOffset OccurredAt,
    string? Notes,
    DateTimeOffset CreatedAt);
