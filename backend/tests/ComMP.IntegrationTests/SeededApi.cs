using System.Net.Http.Headers;
using System.Net.Http.Json;
using ComMP.Api.Endpoints;
using ComMP.Domain.People;
using ComMP.Infrastructure.Persistence;
using ComMP.Infrastructure.Seeding;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ComMP.IntegrationTests;

/// <summary>A migrated and seeded API for one product, shared by the tests of a class.</summary>
public abstract class SeededApi : IAsyncLifetime
{
    private readonly string _product;

    protected SeededApi(string product) => _product = product;

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;

    public string Product => _product;

    public async ValueTask InitializeAsync()
    {
        Factory = TestProducts.CreateFactory(_product);
        await TestProducts.MigrateAsync(Factory);
        await TestProducts.SeedAsync(Factory, _product);
    }

    private readonly System.Collections.Concurrent.ConcurrentBag<Guid> _created = [];

    /// <summary>Marks a person created by a test; it is deleted, with its links, when the fixture ends.</summary>
    public void Track(Guid personId) => _created.Add(personId);

    private readonly System.Collections.Concurrent.ConcurrentBag<Guid> _events = [];
    private readonly System.Collections.Concurrent.ConcurrentBag<Guid> _courses = [];

    /// <summary>Marks an event created by a test; it, its registrations and guest leads it created are deleted at the end.</summary>
    public void TrackEvent(Guid eventId) => _events.Add(eventId);

    public void TrackCourse(Guid courseId) => _courses.Add(courseId);

    private readonly System.Collections.Concurrent.ConcurrentBag<Guid> _obligations = [];

    /// <summary>Marks an obligation created by a test; it and its payments are deleted at the end.</summary>
    public void TrackObligation(Guid obligationId) => _obligations.Add(obligationId);

    private readonly System.Collections.Concurrent.ConcurrentBag<Guid> _content = [];
    private readonly System.Collections.Concurrent.ConcurrentBag<Guid> _media = [];

    /// <summary>Marks a content item created by a test; it, its variants and history are deleted at the end.</summary>
    public void TrackContent(Guid contentId) => _content.Add(contentId);

    /// <summary>Marks an uploaded image; the row and its stored files are deleted at the end.</summary>
    public void TrackMedia(Guid assetId) => _media.Add(assetId);

    public async ValueTask DisposeAsync()
    {
        using (var cleanup = Factory.Services.CreateScope())
        {
            var db = cleanup.ServiceProvider.GetRequiredService<CommpDbContext>();
            var content = _content.ToList();
            await db.ContentItems.Where(c => content.Contains(c.Id)).ExecuteDeleteAsync();
            var media = _media.ToList();
            var storage = cleanup.ServiceProvider.GetRequiredService<ComMP.Application.Content.IObjectStorage>();
            foreach (var key in await db.MediaAssets.Where(m => media.Contains(m.Id)).Select(m => m.StorageKey).ToListAsync())
            {
                await storage.DeleteAsync($"media/original/{key}", CancellationToken.None);
                foreach (var r in ComMP.Application.Content.MediaService.Renditions)
                {
                    await storage.DeleteAsync($"media/public/{key}-{r}.jpg", CancellationToken.None);
                }
            }

            await db.MediaAssets.Where(m => media.Contains(m.Id)).ExecuteDeleteAsync();
            var events = _events.ToList();
            var guests = await db.EventRegistrations.Where(r => events.Contains(r.EventId))
                .Join(db.People.Where(p => p.Source != null && p.Source.StartsWith("event:")), r => r.PersonId, p => p.Id, (r, p) => p.Id)
                .ToListAsync();
            guests.ForEach(_created.Add);
            await db.Events.Where(e => events.Contains(e.Id)).ExecuteDeleteAsync();
            var obligations = _obligations.ToList();
            var attempts = await db.PaymentAttempts.Where(a => obligations.Contains(a.ObligationId)).Select(a => a.Id).ToListAsync();
            var txs = await db.PaymentAllocations.Where(a => obligations.Contains(a.ObligationId)).Select(a => a.TransactionId).ToListAsync();
            await db.PaymentAllocations.Where(a => obligations.Contains(a.ObligationId) || txs.Contains(a.TransactionId)).ExecuteDeleteAsync();
            await db.PaymentTransactions.Where(t => txs.Contains(t.Id) || (t.AttemptId != null && attempts.Contains(t.AttemptId.Value))).ExecuteDeleteAsync();
            foreach (var attempt in attempts)
            {
                var needle = attempt.ToString();
                await db.WebhookDeliveries.Where(d => d.Payload != null && d.Payload.Contains(needle)).ExecuteDeleteAsync();
            }

            await db.PaymentAttempts.Where(a => attempts.Contains(a.Id)).ExecuteDeleteAsync();
            await db.Obligations.Where(o => obligations.Contains(o.Id)).ExecuteDeleteAsync();
            var courses = _courses.ToList();
            await db.Courses.Where(c => courses.Contains(c.Id)).ExecuteDeleteAsync();
        }

        var ids = _created.ToList();
        if (ids.Count > 0)
        {
            using var scope = Factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<CommpDbContext>();
            await db.RoleAssignments.Where(a => ids.Contains(a.PersonId)).ExecuteDeleteAsync();
            await db.BranchAccesses.Where(a => ids.Contains(a.PersonId)).ExecuteDeleteAsync();
            await db.Memberships.Where(a => ids.Contains(a.PersonId)).ExecuteDeleteAsync();
            await db.People.Where(p => ids.Contains(p.Id)).ExecuteDeleteAsync();
        }

        await Factory.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    public Guid SeedId(string kind, string key) => DemoSeeder.Id(_product, kind, key);

    public HttpClient Anonymous() => Factory.CreateClient();

    /// <summary>Signs in through the real OTP flow, reading the code from the Development inbox.</summary>
    public async Task<HttpClient> SignInAsync(string email)
    {
        var tokens = await SignInTokensAsync(email, "mobile");
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        return client;
    }

    public async Task<TokenResponse> SignInTokensAsync(string email, string clientKind)
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = Factory.CreateClient();
        (await client.PostAsJsonAsync("/api/auth/otp/request", new OtpRequest(email), ct)).EnsureSuccessStatusCode();
        var code = (await client.GetFromJsonAsync<DevOtpResponse>($"/api/dev/otp?contact={Uri.EscapeDataString(email)}", ct))!.Code;
        var verify = await client.PostAsJsonAsync("/api/auth/otp/verify", new OtpVerifyRequest(email, code, clientKind), ct);
        verify.EnsureSuccessStatusCode();
        return (await verify.Content.ReadFromJsonAsync<TokenResponse>(ct))!;
    }

    /// <summary>Runs a change directly against the product database (test setup only).</summary>
    public async Task WithDbAsync(Func<CommpDbContext, Task> action)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CommpDbContext>();
        await action(db);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>A new person with no relationship or role, for tests that change access.</summary>
    public async Task<Guid> NewPersonAsync()
    {
        var person = new Person(Guid.CreateVersion7(), "Test", "Kişi " + Guid.NewGuid().ToString("N")[..6], "tr", DateTimeOffset.UtcNow);
        await WithDbAsync(db =>
        {
            db.People.Add(person);
            return Task.CompletedTask;
        });
        Track(person.Id);
        return person.Id;
    }
}

public sealed class AfApi() : SeededApi("af");

public sealed class BudoxApi() : SeededApi("budox");
