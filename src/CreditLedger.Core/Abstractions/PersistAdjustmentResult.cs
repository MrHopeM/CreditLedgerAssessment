using CreditLedger.Core.Domain;

namespace CreditLedger.Core.Abstractions;

public abstract record PersistAdjustmentResult
{
    public record Created(Adjustment Adjustment) : PersistAdjustmentResult;
    
    public record AlreadyExists(Adjustment ExistingAdjustment) : PersistAdjustmentResult;
}