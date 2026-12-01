using System.Net;
using System.Net.Http.Json;
using CreditLedger.Core.Contracts;
using CreditLedger.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CreditLedger.IntegrationTests;

public sealed class LedgerApiTests(LedgerApiFactory factory, Xunit.Abstractions.ITestOutputHelper output) : IClassFixture<LedgerApiFactory>
{
    private const int ConcurrentRequests = 20;
    private static readonly DateTimeOffset OccurredAt = new(2026, 11, 11, 14, 5, 0, TimeSpan.Zero);

    private static string NewId(string prefix) => $"{prefix}-{Guid.NewGuid():N}";

    [Fact]
    public async Task PostAdjustment_NearSimultaneousDuplicateSubmissions_PersistsOnlyOnce()
    {
        var externalId = NewId("adj");
        var customerId = NewId("C");
        var clients = Enumerable.Range(0, ConcurrentRequests).Select(_ => factory.CreateClient()).ToList();
        var startGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var requests = clients.Select(async (client, i) =>
        {
            await startGate.Task;
            var request = new RecordAdjustmentRequest(
                externalId,
                customerId,
                120.00m,
                i == 0 ? "Manual credit" : "Manual credit (retry)",
                OccurredAt.AddSeconds(i % 3),
                null);
            return await client.PostAsJsonAsync("/ledger/adjustments", request);
        }).ToList();

        startGate.SetResult();
        var responses = await Task.WhenAll(requests);

        Assert.All(responses, r => Assert.True(
            r.StatusCode is HttpStatusCode.Created or HttpStatusCode.OK,
            $"Unexpected status code: {r.StatusCode}"));
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LedgerDbContext>();
        Assert.Equal(1, await db.Adjustments.CountAsync(a => a.ExternalAdjustmentId == externalId));

        var balance = await clients[0].GetFromJsonAsync<CustomerBalanceResponse>($"/ledger/customers/{customerId}/balance");
        Assert.NotNull(balance);
        Assert.Equal(120.00m, balance.Balance);

        for (var i = 0; i < responses.Length; i++)
            output.WriteLine($"Client {i + 1,2}: {(int)responses[i].StatusCode} {responses[i].StatusCode}");

        output.WriteLine($"{ConcurrentRequests} concurrent requests: {responses.Count(r => r.StatusCode == HttpStatusCode.Created)} x 201 Created, {responses.Count(r => r.StatusCode == HttpStatusCode.OK)} x 200 OK");
        output.WriteLine($"Rows saved: 1, balance: {balance.Balance}");
    }

    [Fact]
    public async Task PostAdjustment_ConcurrentDistinctSubmissions_AllPersist()
    {
        var customerId = NewId("C");
        var client = factory.CreateClient();

        var requests = Enumerable.Range(0, ConcurrentRequests).Select(i =>
            client.PostAsJsonAsync("/ledger/adjustments", new RecordAdjustmentRequest(
                NewId("adj"), customerId, 10.00m, $"Batch item {i}", OccurredAt, null)));

        var responses = await Task.WhenAll(requests);

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        var balance = await client.GetFromJsonAsync<CustomerBalanceResponse>($"/ledger/customers/{customerId}/balance");
        Assert.NotNull(balance);
        Assert.Equal(200.00m, balance.Balance);
    }

    [Fact]
    public async Task PostAdjustment_RetryWithDifferentReason_ReturnsOriginalWith200()
    {
        var client = factory.CreateClient();
        var externalId = NewId("adj");
        var customerId = NewId("C");

        await client.PostAsJsonAsync("/ledger/adjustments",
            new RecordAdjustmentRequest(externalId, customerId, 120.00m, "Manual credit", OccurredAt, null));
        var retry = await client.PostAsJsonAsync("/ledger/adjustments",
            new RecordAdjustmentRequest(externalId, customerId, 120.00m, "Manual credit (retry)", OccurredAt.AddSeconds(2), null));

        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
        var body = await retry.Content.ReadFromJsonAsync<AdjustmentResponse>();
        Assert.NotNull(body);
        Assert.Equal("Manual credit", body.Reason);
    }

    [Fact]
    public async Task PostAdjustment_SameExternalIdWithDifferentAmount_Returns409Conflict()
    {
        var client = factory.CreateClient();
        var externalId = NewId("adj");
        var customerId = NewId("C");

        var first = await client.PostAsJsonAsync("/ledger/adjustments",
            new RecordAdjustmentRequest(externalId, customerId, 75.00m, "Initial", OccurredAt, null));
        var second = await client.PostAsJsonAsync("/ledger/adjustments",
            new RecordAdjustmentRequest(externalId, customerId, 999.00m, "Changed", OccurredAt, null));

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task PostAdjustment_ThreeDecimalAmount_Returns400()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/ledger/adjustments",
            new RecordAdjustmentRequest(NewId("adj"), NewId("C"), 10.005m, "Test", OccurredAt, null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetBalance_MixedAdjustments_PreservesCentsAndReturnsUtc()
    {
        var client = factory.CreateClient();
        var customerId = NewId("C");

        await client.PostAsJsonAsync("/ledger/adjustments",
            new RecordAdjustmentRequest(NewId("adj"), customerId, 300.75m, "Return", OccurredAt, "RMA-441"));
        await client.PostAsJsonAsync("/ledger/adjustments",
            new RecordAdjustmentRequest(NewId("adj"), customerId, -25.25m, "Fee", OccurredAt.AddMinutes(5), null));

        var balance = await client.GetFromJsonAsync<CustomerBalanceResponse>($"/ledger/customers/{customerId}/balance");

        Assert.NotNull(balance);
        Assert.Equal(275.50m, balance.Balance);
        Assert.Equal(TimeSpan.Zero, balance.AsOf.Offset);
    }

    [Fact]
    public async Task GetBalance_UnknownCustomer_ReturnsZero()
    {
        var client = factory.CreateClient();

        var balance = await client.GetFromJsonAsync<CustomerBalanceResponse>($"/ledger/customers/{NewId("C")}/balance");

        Assert.NotNull(balance);
        Assert.Equal(0.00m, balance.Balance);
    }
}
