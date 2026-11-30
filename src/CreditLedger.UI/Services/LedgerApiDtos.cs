namespace CreditLedger.UI.Services;

// The UI's own copy of the API's JSON shapes, so the UI never references Core.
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
