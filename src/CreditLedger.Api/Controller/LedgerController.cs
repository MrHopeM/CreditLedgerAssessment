using CreditLedger.Core.Contracts;
using CreditLedger.Core.Services;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace CreditLedger.Api.Controller;


[ApiController]
[Route("ledger")]
public class LedgerController(
    LedgerService ledgerservice,
    IValidator<RecordAdjustmentRequest> validator) : ControllerBase
{
    [HttpPost("adjustments")]
    [ProducesResponseType(typeof(AdjustmentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(AdjustmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]

    public async Task<IActionResult> RecordAdjustment(
        [FromBody] RecordAdjustmentRequest request,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            foreach (var error in validation.Errors)
                ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            
            return ValidationProblem(ModelState);
        }

        var outcome = await ledgerservice.RecordAdjustmentAsync(request, cancellationToken);

        return outcome switch
        {
            RecordAdjustmentOutcome.Created created =>
                CreatedAtAction(
                    nameof(GetCustomerAdjustments),
                    new { customerId = created.Adjustment.CustomerId },
                    created.Adjustment),

            RecordAdjustmentOutcome.DuplicateReplay replay =>
                Ok(replay.Adjustment),

            RecordAdjustmentOutcome.Conflict conflict =>
                Conflict(new ProblemDetails
                {
                    Title = "Duplicate External Adjustment Id with conflicting payload",
                    Detail = conflict.Message,
                    Status = StatusCodes.Status409Conflict
                }),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    [HttpGet("customers/{customerId}/balance")]
    [ProducesResponseType(typeof(CustomerBalanceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]

    public async Task<IActionResult> GetBalance(
        [FromRoute] string customerId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(customerId))
            return BadRequest(new ProblemDetails { Title = "Customer ID is required" });

        var balance = await ledgerservice.GetBalanceAsync(customerId, cancellationToken);
        return Ok(balance);
    }

    [HttpGet("customers/{customerId}/adjustments")]
    [ProducesResponseType(typeof(IReadOnlyList<AdjustmentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]

    public async Task<IActionResult> GetCustomerAdjustments(
        [FromRoute] string customerId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(customerId))
            return BadRequest(new ProblemDetails { Title = "Customer ID is required" });

        var adjustments = await ledgerservice.GetCustomerAdjustmentAsync(customerId, cancellationToken);
        return Ok(adjustments);
    }
}