using CreditLedger.Core.Abstractions;
using CreditLedger.Core.Contracts;
using CreditLedger.Core.Domain;

namespace CreditLedger.Core.Services;


public abstract record RecordAdjustmentOutcome
{
    public record Created(AdjustmentResponse Adjustment) : RecordAdjustmentOutcome;
    
    public record DuplicateReplay(AdjustmentResponse Adjustment) : RecordAdjustmentOutcome;
    
    public record Conflict(string Message) : RecordAdjustmentOutcome;
}

public class LedgerService
{
    private readonly IAdjustmentWriter _writer;
    private readonly IAdjustmentReader _reader;
    private readonly TimeProvider _timeProvider;

    public LedgerService(
        IAdjustmentWriter writer,
        IAdjustmentReader reader,
        TimeProvider timeProvider)
    {
        _writer = writer;
        _reader = reader;
        _timeProvider = timeProvider;
    }

    public async Task<RecordAdjustmentOutcome> RecordAdjustmentAsync(
        RecordAdjustmentRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var nowUtc = _timeProvider.GetUtcNow();
        
        var adjustment = Adjustment.Create(
            request.ExternalAdjustmentId,
            request.CustomerId,
            request.Amount,
            request.Reason,
            request.OccurredAt,
            request.Notes,
            nowUtc);

        var persistResult = await _writer.TryAddAsync(adjustment, cancellationToken);

        return persistResult switch
        {
            PersistAdjustmentResult.Created created =>
                new RecordAdjustmentOutcome.Created(ToResponse(created.Adjustment)),
            
            PersistAdjustmentResult.AlreadyExists existing =>
                existing.ExistingAdjustment.IsSameAdjustmentAs(adjustment.CustomerId, adjustment.Amount)
                ? new RecordAdjustmentOutcome.DuplicateReplay(ToResponse(existing.ExistingAdjustment))
                : new RecordAdjustmentOutcome.Conflict(
                    $"ExternalAdjustmentId '{adjustment.ExternalAdjustmentId}' already exists with a different customer or amount."),
            _=> throw new InvalidOperationException("Unexpected result from record adjustment.")
                
        };
    }

    public async Task<CustomerBalanceResponse> GetBalanceAsync(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(customerId))
            throw new ArgumentNullException("Customer Id is required", nameof(customerId));
        
        var trimmedCustomerId = customerId.Trim();
        var asOfUtc = _timeProvider.GetUtcNow();
        var balance = await _reader.GetBalanceAsync(trimmedCustomerId, asOfUtc, cancellationToken);

        return new CustomerBalanceResponse(trimmedCustomerId, balance, asOfUtc);
    }

    public async Task<IReadOnlyList<AdjustmentResponse>> GetCustomerAdjustmentAsync(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        if(string.IsNullOrWhiteSpace(customerId))
            throw new ArgumentNullException("Customer Id is required", nameof(customerId));

        var items = await _reader.GetByCustomerAsync(customerId.Trim(), cancellationToken);
        return items.Select(ToResponse).ToList();
    }

    private static AdjustmentResponse ToResponse(Adjustment a) =>
        new(
            a.Id,
            a.ExternalAdjustmentId,
            a.CustomerId,
            a.Amount,
            a.Reason,
            a.OccurredAt,
            a.Notes,
            a.CreatedAt);
}