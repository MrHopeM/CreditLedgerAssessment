using System.Diagnostics;
using System.Net;
using CreditLedger.UI.Models;
using CreditLedger.UI.Services;
using Microsoft.AspNetCore.Mvc;

namespace CreditLedger.UI.Controllers;

// Read-only ops page: enter a customer ID, see the balance and the most recent adjustments.
public class HomeController(ILedgerApiClient ledgerApi, ILogger<HomeController> logger) : Controller
{
    private const int RecentCount = 10;

    // GET /?customerId=C00123 — a GET form keeps lookups bookmarkable and safe to refresh.
    [HttpGet]
    public async Task<IActionResult> Index(string? customerId, CancellationToken cancellationToken)
    {
        var model = new BalanceLookupViewModel { CustomerId = customerId?.Trim() };

        if (string.IsNullOrWhiteSpace(model.CustomerId))
        {
            return View(model);
        }

        try
        {
            model.Balance = await ledgerApi.GetBalanceAsync(model.CustomerId, cancellationToken);

            // The API returns newest first; the page shows the latest few.
            var adjustments = await ledgerApi.GetAdjustmentsAsync(model.CustomerId, cancellationToken);
            model.RecentAdjustments = adjustments.Take(RecentCount).ToList();
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.BadRequest)
        {
            model.ErrorMessage = "That customer ID isn't valid.";
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Ledger API call failed for customer {CustomerId}", model.CustomerId);
            model.ErrorMessage = "The ledger service is unavailable. Check the API is running and try again.";
        }

        return View(model);
    }

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
