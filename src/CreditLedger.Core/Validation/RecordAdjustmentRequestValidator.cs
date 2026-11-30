using CreditLedger.Core.Contracts;
using CreditLedger.Core.Domain;
using FluentValidation;

namespace CreditLedger.Core.Validation;

public sealed class RecordAdjustmentRequestValidator : AbstractValidator<RecordAdjustmentRequest>
{
    public RecordAdjustmentRequestValidator()
    {
        RuleFor(x => x.ExternalAdjustmentId)
            .NotEmpty().WithMessage("External adjustment Id is required.")
            .MaximumLength(Adjustment.ExternalAdjustmentIdMaxLength);

        RuleFor(x => x.CustomerId)
            .NotEmpty().WithMessage("Customer Id is required.")
            .MaximumLength(Adjustment.CustomerIdMaxLength);

        RuleFor(x => x.Amount)
            .NotEqual(0m).WithMessage("Amount cannot be zero.")
            .Must(amount => amount == decimal.Round(amount, 2))
            .WithMessage("Amount cannot have more than two decimal places.");

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Reason is required.")
            .MaximumLength(Adjustment.ReasonMaxLength);

        RuleFor(x => x.OccurredAt)
            .NotEqual(default(DateTimeOffset))
            .WithMessage("OccurredAt is required and must be an ISO 8601 timestamp.");

        RuleFor(x => x.Notes)
            .MaximumLength(Adjustment.NotesMaxLength);
    }
}
