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

    public async ValueTask DisposeAsync()
    {
        using (var cleanup = Factory.Services.CreateScope())
        {
            var db = cleanup.ServiceProvider.GetRequiredService<CommpDbContext>();
            var events = _events.ToList();
            var guests = await db.EventRegistrations.Where(r => events.Contains(r.EventId))
                .Join(db.People.Where(p => p.Source != null && p.Source.StartsWith("event:")), r => r.PersonId, p => p.Id, (r, p) => p.Id)
                .ToListAsync();
            guests.ForEach(_created.Add);
            await db.Events.Where(e => events.Contains(e.Id)).ExecuteDeleteAsync();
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
