using ComMP.Domain.Common;
using ComMP.Domain.Finance;
using ComMP.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ComMP.UnitTests;

public sealed class FinanceDomainTests
{
    private static readonly DateOnly Today = new(2026, 12, 12);

    private static Obligation New(decimal amount = 300m, int dueInDays = 5) =>
        new(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), null, "Aidat", amount, "TRY", Today.AddDays(dueInDays), DateTimeOffset.UtcNow);

    [Fact]
    public void Status_is_derived_from_allocations_and_dates()
    {
        Assert.Equal(ObligationStatus.Expected, New().StatusOn(Today));
        Assert.Equal(ObligationStatus.Overdue, New(dueInDays: -1).StatusOn(Today));
        var o = New();
        Assert.Equal(100m, o.Allocate(100m, "TRY"));
        Assert.Equal(ObligationStatus.PartiallyPaid, o.StatusOn(Today));
        Assert.Equal(200m, o.Allocate(500m, "TRY")); // never more than outstanding
        Assert.Equal(ObligationStatus.Paid, o.StatusOn(Today));
        o.Refund(300m);
        Assert.Equal(ObligationStatus.Refunded, o.StatusOn(Today));
        var exempt = New(dueInDays: -10);
        exempt.Exempt(DateTimeOffset.UtcNow);
        Assert.Equal(ObligationStatus.Exempt, exempt.StatusOn(Today));
        Assert.Equal(0m, exempt.Outstanding);
    }

    [Fact]
    public void Money_rules_reject_bad_amounts_and_currencies()
    {
        Assert.Throws<DomainException>(() => New(0m));
        Assert.Throws<DomainException>(() => New(10.005m));
        Assert.Throws<DomainException>(() => New().Allocate(10m, "EUR"));
        Assert.Throws<DomainException>(() => New().Refund(1m));
        Assert.Throws<DomainException>(() => MoneyGuard.Currency("TL"));
    }

    [Fact]
    public void The_payment_simulator_cannot_start_in_production()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Payments:Provider"] = "simulated",
            ["Payments:SimulatorWebhookSecret"] = "a-real-looking-secret-from-a-vault-0123456789",
        }).Build();
        var services = new ServiceCollection().AddLogging();
        services.AddInfrastructure(config, isDevelopment: false, isProduction: true);
        using var provider = services.BuildServiceProvider();
        var ex = Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<Infrastructure.Payments.PaymentOptions>>().Value);
        Assert.Contains("DEMO ONLY", ex.Message, StringComparison.Ordinal);
    }
}
