namespace CreditLedger.Core.Contracts;


public record RecordAdjustmentRequest(
    string ExternalAdjustmentId,
    string CustomerId,
    decimal Amount,
    string Reason,
    DateTimeOffset OccurredAt,
    string? Notes);

public record AdjustmentResponse(
    long Id,
    string ExternalAdjustmentId,
    string CustomerId,
    decimal Amount,
    string Reason,
    DateTimeOffset OccurredAt,
    string? Notes,
    DateTimeOffset CreatedAt);

public record CustomerBalanceResponse(
    string CustomerId,
    decimal Balance,
    DateTimeOffset AsOf);

public class AdjustmentContracts
{
    
}