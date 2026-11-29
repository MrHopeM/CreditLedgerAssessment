namespace CreditLedger.Core.Domain;

public class Adjustment
{
    public const int ExternalAdjustmentIdMaxLength = 100;
    public const int CustomerIdMaxLength = 50;
    public const int ReasonMaxLength = 200;
    public const int NotesMaxLength = 500;

    public long Id { get; private set; }
    public string ExternalAdjustmentId { get; private set; } = String.Empty;
    public string CustomerId { get; private set; } = String.Empty;
    public decimal Amount { get; private set; }
    public string Reason { get; private set; } = String.Empty;
    public string? Notes { get; private set; } 
    public DateTimeOffset OccurredAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    
    private Adjustment() { }

    public static Adjustment Create(
        string externalAdjustmentId,
        string customerId,
        decimal amount,
        string reason,
        DateTimeOffset occurredAt,
        string? notes,
        DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(externalAdjustmentId))
            throw new ArgumentException("External adjustment Id is required", nameof(externalAdjustmentId));

        if (string.IsNullOrWhiteSpace(customerId))
            throw new ArgumentException("Customer Id is required", nameof(customerId));

        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Reason is required", nameof(reason));

        var trimmedExternalId = externalAdjustmentId.Trim();
        var trimmedCustomerId = customerId.Trim();
        var trimmedReason = reason.Trim();
        var trimmedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

        if (trimmedExternalId.Length > ExternalAdjustmentIdMaxLength)
            throw new ArgumentException($"External adjustment ID cannot exceed {ExternalAdjustmentIdMaxLength}",
                nameof(ExternalAdjustmentIdMaxLength));

        if (trimmedCustomerId.Length > CustomerIdMaxLength)
            throw new ArgumentException($"Customer Id cannot exceed {CustomerIdMaxLength}",
                nameof(CustomerIdMaxLength));

        if (trimmedReason.Length > ReasonMaxLength)
            throw new ArgumentException($"Reason cannot exceed {ReasonMaxLength}", nameof(ReasonMaxLength));

        if (trimmedNotes is not null && trimmedNotes.Length > NotesMaxLength)
            throw new ArgumentException($"Notes cannot exceed {NotesMaxLength} characters", nameof(NotesMaxLength));

        if (amount == 0)
            throw new ArgumentException("Amount cannot be zero", nameof(amount));

        if (amount != decimal.Round(amount, 2))
            throw new ArgumentException("Amount cannot have more than 2 decimal places", nameof(amount));

        return new Adjustment
        {
            ExternalAdjustmentId = trimmedExternalId,
            CustomerId = trimmedCustomerId,
            Amount = amount,
            Reason = trimmedReason,
            Notes = trimmedNotes,
            OccurredAt = occurredAt.ToUniversalTime(),
            CreatedAt = createdAt.ToUniversalTime()
        };
    }
    
    public bool IsSameAdjustmentAs(string customerId, decimal amount)
    => CustomerId == customerId && Amount == amount;   
    
}