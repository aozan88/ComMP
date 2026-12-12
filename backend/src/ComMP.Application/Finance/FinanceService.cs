using System.Globalization;
using System.Text;
using ComMP.Application.Audit;
using ComMP.Application.Common;
using ComMP.Application.IdentityAccess;
using ComMP.Application.Organization;
using ComMP.Domain.Common;
using ComMP.Domain.Finance;
using ComMP.Domain.IdentityAccess;
using Microsoft.EntityFrameworkCore;

namespace ComMP.Application.Finance;

/// <summary>
/// Finance (Milestone 4): purposes mapped to accounts, dues plans, obligations, manual payments,
/// online checkout and refunds. Obligations are scoped by their purpose: organization-wide or the
/// purpose's sub-organization (D-13). Payment state is never a manual field (D-07).
/// </summary>
public sealed class FinanceService(
    IAppDbContext db,
    ICurrentUser user,
    AccessService access,
    OrganizationContext org,
    AuditLog audit,
    IPaymentProvider provider)
{
    private DateOnly Today => DateOnly.FromDateTime(access.Now.UtcDateTime);

    // ---------- reference data ----------

    public async Task<IReadOnlyList<PurposeDto>> PurposesAsync(CancellationToken ct)
    {
        await access.RequireAnywhereAsync(Permissions.FinanceRead, ct).ConfigureAwait(false);
        var rows = await db.FinancialPurposes.AsNoTracking()
            .Join(db.FinancialAccounts.AsNoTracking(), p => p.FinancialAccountId, a => a.Id, (p, a) => new { p, a })
            .OrderBy(x => x.p.Name).ToListAsync(ct).ConfigureAwait(false);
        var subs = await db.SubOrganizations.AsNoTracking().ToDictionaryAsync(s => s.Id, s => s.Name, ct).ConfigureAwait(false);
        return rows.Select(x => new PurposeDto(x.p.Id, x.p.Key, x.p.Name, x.p.Category.ToString(), x.p.SubOrganizationId,
            x.p.SubOrganizationId is { } s ? subs.GetValueOrDefault(s) : null,
            new FinancialAccountDto(x.a.Id, x.a.Name, x.a.LegalRecipient, x.a.Currency))).ToList();
    }

    public async Task<IReadOnlyList<DuesPlanDto>> PlansAsync(CancellationToken ct)
    {
        await access.RequireAnywhereAsync(Permissions.FinanceRead, ct).ConfigureAwait(false);
        return await db.DuesPlans.AsNoTracking()
            .Join(db.FinancialPurposes.AsNoTracking(), d => d.PurposeId, p => p.Id, (d, p) => new { d, p })
            .OrderBy(x => x.p.Name).ThenBy(x => x.d.Name)
            .Select(x => new DuesPlanDto(x.d.Id, x.p.Id, x.p.Name, x.d.Name, x.d.Amount, x.d.Currency, x.d.Recurrence.ToString(),
                x.d.EffectiveFrom, x.d.EffectiveTo, x.d.CourseId))
            .ToListAsync(ct).ConfigureAwait(false);
    }

    public async Task<DuesPlanDto> CreatePlanAsync(SaveDuesPlanRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var purpose = await PurposeAsync(request.PurposeId, Permissions.FinanceManage, ct).ConfigureAwait(false);
        var account = await db.FinancialAccounts.SingleAsync(a => a.Id == purpose.FinancialAccountId, ct).ConfigureAwait(false);
        if (!string.Equals(account.Currency, request.Currency, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("validation", $"This purpose settles in {account.Currency}.");
        }

        var plan = new DuesPlan(Guid.CreateVersion7(), purpose.Id, request.Name, request.Amount, request.Currency, Parse<Recurrence>(request.Recurrence),
            request.EffectiveFrom, request.EffectiveTo, request.CourseId);
        db.DuesPlans.Add(plan);
        await audit.RecordAsync("finance.plan.created", "DuesPlan", plan.Id, $"purpose={purpose.Key}", ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (await PlansAsync(ct).ConfigureAwait(false)).First(p => p.Id == plan.Id);
    }

    // ---------- obligations ----------

    public async Task<IReadOnlyList<ObligationDto>> ObligationsAsync(Guid? personId, string? status, CancellationToken ct)
    {
        var allowed = await AllowedPurposesAsync(Permissions.FinanceRead, ct).ConfigureAwait(false);
        var query = db.Obligations.AsNoTracking().Where(o => allowed.Contains(o.PurposeId));
        if (personId is { } p)
        {
            query = query.Where(o => o.PersonId == p);
        }

        var list = await ToDtosAsync(await query.OrderBy(o => o.DueOn).Take(1000).ToListAsync(ct).ConfigureAwait(false), ct).ConfigureAwait(false);
        return string.IsNullOrWhiteSpace(status) ? list : list.Where(o => o.Status == status).ToList();
    }

    public async Task<ObligationDto> CreateObligationAsync(CreateObligationRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var purpose = await PurposeAsync(request.PurposeId, Permissions.FinanceManage, ct).ConfigureAwait(false);
        if (!await db.People.AnyAsync(p => p.Id == request.PersonId, ct).ConfigureAwait(false))
        {
            throw new NotFoundException("Person");
        }

        decimal amount;
        string currency;
        string description;
        if (request.DuesPlanId is { } planId)
        {
            var plan = await db.DuesPlans.SingleOrDefaultAsync(d => d.Id == planId && d.PurposeId == purpose.Id, ct).ConfigureAwait(false)
                ?? throw new DomainException("validation", "The plan does not belong to this purpose.");
            if (!plan.IsEffectiveOn(request.DueOn))
            {
                throw new DomainException("validation", "The plan is not effective on the due date.");
            }

            (amount, currency, description) = (request.Amount ?? plan.Amount, plan.Currency, request.Description ?? plan.Name);
        }
        else
        {
            (amount, currency, description) = (request.Amount ?? throw new DomainException("validation", "Give an amount or a plan."),
                request.Currency ?? throw new DomainException("validation", "Give a currency."), request.Description ?? purpose.Name);
        }

        var obligation = new Obligation(Guid.CreateVersion7(), purpose.OrganizationId, request.PersonId, purpose.Id, request.DuesPlanId, description,
            amount, currency, request.DueOn, access.Now);
        db.Obligations.Add(obligation);
        await audit.RecordAsync("finance.obligation.created", "Obligation", obligation.Id, $"person={request.PersonId}", ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (await ToDtosAsync([obligation], ct).ConfigureAwait(false))[0];
    }

    public async Task<ObligationDto> ExemptAsync(Guid obligationId, CancellationToken ct)
    {
        var obligation = await ObligationAsync(obligationId, Permissions.FinanceManage, ct).ConfigureAwait(false);
        obligation.Exempt(access.Now);
        await audit.RecordAsync("finance.obligation.exempted", "Obligation", obligationId, null, ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (await ToDtosAsync([obligation], ct).ConfigureAwait(false))[0];
    }

    // ---------- payments ----------

    /// <summary>Cash, POS or bank transfer recorded by staff (FIN-03). Online payments only arrive by webhook.</summary>
    public async Task<TransactionDto> RecordManualPaymentAsync(ManualPaymentRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var method = Parse<PaymentMethod>(request.Method);
        if (method == PaymentMethod.Online)
        {
            throw new DomainException("validation", "Online payments are confirmed only by the provider's webhook.");
        }

        var obligation = await ObligationAsync(request.ObligationId, Permissions.FinanceManage, ct).ConfigureAwait(false);
        var occurred = new DateTimeOffset(request.ReceivedOn.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var tx = new PaymentTransaction(Guid.CreateVersion7(), obligation.OrganizationId, obligation.PersonId, TransactionKind.Payment, method,
            request.Amount, request.Currency, occurred, null, null, null, user.RequirePersonId(), request.ExternalReference);
        var applied = obligation.Allocate(request.Amount, MoneyGuard.Currency(request.Currency));
        if (applied < request.Amount)
        {
            throw new DomainException("validation", $"The amount exceeds the outstanding {obligation.Outstanding + applied} {obligation.Currency}.");
        }

        db.PaymentTransactions.Add(tx);
        db.PaymentAllocations.Add(new PaymentAllocation(Guid.CreateVersion7(), tx.Id, obligation.Id, applied));
        // Never log payment details beyond ids and method.
        await audit.RecordAsync("finance.payment.recorded", "Obligation", obligation.Id, $"transaction={tx.Id} method={method}", ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (await TransactionsAsync(obligation.PersonId, ct).ConfigureAwait(false)).First(t => t.Id == tx.Id);
    }

    public async Task<IReadOnlyList<TransactionDto>> TransactionsAsync(Guid? personId, CancellationToken ct)
    {
        var allowed = await AllowedPurposesAsync(Permissions.FinanceRead, ct).ConfigureAwait(false);
        var visibleTx = db.PaymentAllocations.Where(a => db.Obligations.Any(o => o.Id == a.ObligationId && allowed.Contains(o.PurposeId)))
            .Select(a => a.TransactionId);
        var query = db.PaymentTransactions.AsNoTracking().Where(t => visibleTx.Contains(t.Id));
        if (personId is { } p)
        {
            query = query.Where(t => t.PersonId == p);
        }

        var rows = await query.OrderByDescending(t => t.OccurredAtUtc).Take(500)
            .Select(t => new
            {
                t,
                Name = db.People.Where(x => x.Id == t.PersonId).Select(x => x.GivenName + " " + x.FamilyName).FirstOrDefault(),
                Obligations = db.PaymentAllocations.Where(a => a.TransactionId == t.Id).Select(a => a.ObligationId).ToList(),
            })
            .ToListAsync(ct).ConfigureAwait(false);
        return rows.Select(x => new TransactionDto(x.t.Id, x.t.PersonId, x.Name ?? string.Empty, x.t.Kind.ToString(), x.t.Method.ToString(), x.t.Amount,
            x.t.Currency, x.t.OccurredAtUtc, x.t.Provider, x.t.ProviderTransactionId, x.t.ExternalReference, x.t.AttemptId, x.Obligations)).ToList();
    }

    /// <summary>
    /// Refunds a manual payment directly. An online payment is refunded through its provider, and the
    /// ledger changes only when the provider's refund webhook arrives.
    /// </summary>
    public async Task<TransactionDto> RefundManualAsync(Guid transactionId, RefundRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var tx = await db.PaymentTransactions.SingleOrDefaultAsync(t => t.Id == transactionId && t.Kind == TransactionKind.Payment, ct).ConfigureAwait(false)
            ?? throw new NotFoundException("Transaction");
        if (tx.Method == PaymentMethod.Online)
        {
            throw new DomainException("validation", "Online payments are refunded through the provider.");
        }

        var allocation = await db.PaymentAllocations.FirstAsync(a => a.TransactionId == tx.Id, ct).ConfigureAwait(false);
        var obligation = await ObligationAsync(allocation.ObligationId, Permissions.FinanceManage, ct).ConfigureAwait(false);
        obligation.Refund(MoneyGuard.Positive(request.Amount, nameof(request.Amount)));
        var refund = new PaymentTransaction(Guid.CreateVersion7(), tx.OrganizationId, tx.PersonId, TransactionKind.Refund, tx.Method, request.Amount,
            tx.Currency, access.Now, null, null, null, user.RequirePersonId(), null, tx.Id);
        db.PaymentTransactions.Add(refund);
        db.PaymentAllocations.Add(new PaymentAllocation(Guid.CreateVersion7(), refund.Id, obligation.Id, request.Amount));
        await audit.RecordAsync("finance.refund.recorded", "Obligation", obligation.Id, $"transaction={refund.Id}", ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (await TransactionsAsync(tx.PersonId, ct).ConfigureAwait(false)).First(t => t.Id == refund.Id);
    }

    public async Task<IReadOnlyList<FinanceSummaryRow>> SummaryAsync(CancellationToken ct)
    {
        var allowed = await AllowedPurposesAsync(Permissions.FinanceRead, ct).ConfigureAwait(false);
        var obligations = await db.Obligations.AsNoTracking().Where(o => allowed.Contains(o.PurposeId)).ToListAsync(ct).ConfigureAwait(false);
        var purposes = await db.FinancialPurposes.AsNoTracking().ToDictionaryAsync(p => p.Id, ct).ConfigureAwait(false);
        var today = Today;
        return obligations.Where(o => o.ExemptedAtUtc is null)
            .GroupBy(o => (o.PurposeId, o.Currency))
            .Select(g => new FinanceSummaryRow(purposes[g.Key.PurposeId].Name, purposes[g.Key.PurposeId].Category.ToString(), g.Key.Currency,
                g.Sum(o => o.Amount), g.Sum(o => o.PaidAmount), g.Sum(o => o.Outstanding), g.Count(o => o.StatusOn(today) == ObligationStatus.Overdue)))
            .OrderBy(r => r.PurposeName).ToList();
    }

    /// <summary>CSV export of obligations in scope (FIN-09 basic export). Exports are audited.</summary>
    public async Task<string> ExportCsvAsync(CancellationToken ct)
    {
        var rows = await ObligationsAsync(null, null, ct).ConfigureAwait(false);
        var sb = new StringBuilder("person,purpose,description,amount,paid,outstanding,currency,due_on,status,legal_recipient\n");
        static string Q(string s) => "\"" + s.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
        foreach (var r in rows)
        {
            sb.Append(CultureInfo.InvariantCulture, $"{Q(r.PersonName)},{Q(r.PurposeName)},{Q(r.Description)},{r.Amount},{r.PaidAmount},{r.Outstanding},{r.Currency},{r.DueOn:yyyy-MM-dd},{r.Status},{Q(r.LegalRecipient)}\n");
        }

        await audit.RecordAsync("finance.exported", "Obligation", null, $"rows={rows.Count}", ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return sb.ToString();
    }

    // ---------- the member's own view ----------

    public async Task<IReadOnlyList<ObligationDto>> MineAsync(CancellationToken ct)
    {
        var personId = user.RequirePersonId();
        var list = await db.Obligations.AsNoTracking().Where(o => o.PersonId == personId).OrderBy(o => o.DueOn).ToListAsync(ct).ConfigureAwait(false);
        return await ToDtosAsync(list, ct).ConfigureAwait(false);
    }

    /// <summary>Starts a hosted checkout for the caller's own obligation. Nothing is paid until the webhook arrives.</summary>
    public async Task<CheckoutDto> CheckoutAsync(Guid obligationId, CancellationToken ct)
    {
        var personId = user.RequirePersonId();
        var obligation = await db.Obligations.AsNoTracking().SingleOrDefaultAsync(o => o.Id == obligationId && o.PersonId == personId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException("Obligation");
        if (obligation.Outstanding <= 0)
        {
            throw new DomainException("conflict", "Nothing is outstanding on this obligation.");
        }

        var attempt = new PaymentAttempt(Guid.CreateVersion7(), obligation.OrganizationId, obligation.Id, personId, provider.Name, obligation.Outstanding,
            obligation.Currency, access.Now);
        db.PaymentAttempts.Add(attempt);
        await audit.RecordAsync("finance.checkout.started", "Obligation", obligation.Id, $"attempt={attempt.Id} provider={provider.Name}", ct).ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return new CheckoutDto(attempt.Id, provider.CheckoutUrl(attempt.Id), provider.Name, provider.IsDemo, attempt.Amount, attempt.Currency);
    }

    public async Task<PaymentAttemptDto> MyAttemptAsync(Guid attemptId, CancellationToken ct)
    {
        var personId = user.RequirePersonId();
        var attempt = await db.PaymentAttempts.AsNoTracking().SingleOrDefaultAsync(a => a.Id == attemptId && a.PersonId == personId, ct).ConfigureAwait(false)
            ?? throw new NotFoundException("Payment attempt");
        var obligation = await db.Obligations.AsNoTracking().SingleAsync(o => o.Id == attempt.ObligationId, ct).ConfigureAwait(false);
        return new PaymentAttemptDto(attempt.Id, attempt.ObligationId, attempt.Status.ToString(), attempt.Amount, attempt.Currency, attempt.Provider,
            provider.IsDemo, attempt.CreatedAtUtc, attempt.CompletedAtUtc, obligation.StatusOn(Today).ToString());
    }

    /// <summary>The profile card's payment status (D-07), for callers who may read it.</summary>
    public async Task<IReadOnlyList<PaymentSummaryLine>> SummaryForPersonAsync(Guid personId, CancellationToken ct)
    {
        var obligations = await db.Obligations.AsNoTracking().Where(o => o.PersonId == personId && o.ExemptedAtUtc == null).ToListAsync(ct).ConfigureAwait(false);
        var purposes = await db.FinancialPurposes.AsNoTracking().ToDictionaryAsync(p => p.Id, p => p.Name, ct).ConfigureAwait(false);
        var today = Today;
        return obligations.GroupBy(o => (o.PurposeId, o.Currency))
            .Select(g => new PaymentSummaryLine(purposes.GetValueOrDefault(g.Key.PurposeId) ?? string.Empty, g.Key.Currency, g.Sum(o => o.Outstanding),
                g.Count(o => o.Outstanding > 0), g.Count(o => o.StatusOn(today) == ObligationStatus.Overdue)))
            .OrderBy(l => l.PurposeName).ToList();
    }

    public async Task<IReadOnlyList<WebhookDeliveryDto>> WebhookDeliveriesAsync(CancellationToken ct)
    {
        await access.RequireAnywhereAsync(Permissions.FinanceManage, ct).ConfigureAwait(false);
        return await db.WebhookDeliveries.AsNoTracking().OrderByDescending(d => d.ReceivedAtUtc).Take(200)
            .Select(d => new WebhookDeliveryDto(d.Id, d.Provider, d.EventId, d.EventType, d.ReceivedAtUtc, d.Outcome, d.DuplicateCount))
            .ToListAsync(ct).ConfigureAwait(false);
    }

    /// <summary>Checks Finance.Manage on the obligation behind a payment attempt (online refunds).</summary>
    public async Task RequireManageForAttemptAsync(Guid attemptId, CancellationToken ct)
    {
        var obligationId = await db.PaymentAttempts.Where(a => a.Id == attemptId).Select(a => (Guid?)a.ObligationId).SingleOrDefaultAsync(ct).ConfigureAwait(false)
            ?? throw new NotFoundException("Payment attempt");
        await ObligationAsync(obligationId, Permissions.FinanceManage, ct).ConfigureAwait(false);
    }

    public Task RequireManageAnywhereAsync(CancellationToken ct) => access.RequireAnywhereAsync(Permissions.FinanceManage, ct);

    // ---------- helpers ----------

    public static AccessScope ScopeOf(FinancialPurpose p) => new(p.OrganizationId, SubOrganizationId: p.SubOrganizationId);

    private async Task<List<Guid>> AllowedPurposesAsync(string permission, CancellationToken ct)
    {
        var profile = await access.ProfileAsync(ct).ConfigureAwait(false);
        if (!profile.HasAnywhere(permission, access.Now))
        {
            throw new ForbiddenException(permission);
        }

        var purposes = await db.FinancialPurposes.AsNoTracking().ToListAsync(ct).ConfigureAwait(false);
        return purposes.Where(p => profile.Has(permission, ScopeOf(p), access.Now)).Select(p => p.Id).ToList();
    }

    private async Task<FinancialPurpose> PurposeAsync(Guid purposeId, string permission, CancellationToken ct)
    {
        var organizationId = await org.OrganizationIdAsync(ct).ConfigureAwait(false);
        var purpose = await db.FinancialPurposes.SingleOrDefaultAsync(p => p.Id == purposeId && p.OrganizationId == organizationId, ct).ConfigureAwait(false)
            ?? throw new DomainException("validation", "Unknown purpose.");
        await access.RequireAsync(permission, ScopeOf(purpose), ct).ConfigureAwait(false);
        return purpose;
    }

    private async Task<Obligation> ObligationAsync(Guid obligationId, string permission, CancellationToken ct)
    {
        var obligation = await db.Obligations.SingleOrDefaultAsync(o => o.Id == obligationId, ct).ConfigureAwait(false) ?? throw new NotFoundException("Obligation");
        var purpose = await db.FinancialPurposes.AsNoTracking().SingleAsync(p => p.Id == obligation.PurposeId, ct).ConfigureAwait(false);
        await access.RequireAsync(permission, ScopeOf(purpose), ct).ConfigureAwait(false);
        return obligation;
    }

    private async Task<IReadOnlyList<ObligationDto>> ToDtosAsync(IReadOnlyList<Obligation> obligations, CancellationToken ct)
    {
        var purposeIds = obligations.Select(o => o.PurposeId).Distinct().ToList();
        var purposes = await db.FinancialPurposes.AsNoTracking().Where(p => purposeIds.Contains(p.Id))
            .Join(db.FinancialAccounts.AsNoTracking(), p => p.FinancialAccountId, a => a.Id, (p, a) => new { p, a.LegalRecipient })
            .ToDictionaryAsync(x => x.p.Id, ct).ConfigureAwait(false);
        var personIds = obligations.Select(o => o.PersonId).Distinct().ToList();
        var names = await db.People.AsNoTracking().Where(p => personIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.GivenName + " " + p.FamilyName, ct).ConfigureAwait(false);
        var today = Today;
        return obligations.Select(o => new ObligationDto(o.Id, o.PersonId, names.GetValueOrDefault(o.PersonId) ?? string.Empty, o.PurposeId,
            purposes[o.PurposeId].p.Name, purposes[o.PurposeId].p.Category.ToString(), o.Description, o.Amount, o.PaidAmount, o.Outstanding, o.Currency,
            o.DueOn, o.StatusOn(today).ToString(), purposes[o.PurposeId].LegalRecipient)).ToList();
    }

    private static T Parse<T>(string value) where T : struct, Enum =>
        Enum.TryParse<T>(value, ignoreCase: false, out var parsed) && Enum.IsDefined(parsed)
            ? parsed
            : throw new DomainException("validation", $"Unknown {typeof(T).Name} '{value}'.");
}
