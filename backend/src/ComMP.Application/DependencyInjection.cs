using ComMP.Application.Audit;
using ComMP.Application.Content;
using ComMP.Application.Courses;
using ComMP.Application.Events;
using ComMP.Application.Finance;
using ComMP.Application.IdentityAccess;
using ComMP.Application.Organization;
using ComMP.Application.People;
using ComMP.Application.Platform;
using Microsoft.Extensions.DependencyInjection;

namespace ComMP.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<GetSystemStatus>();

        services.AddScoped<OrganizationContext>();
        services.AddScoped<OrganizationQueries>();
        services.AddScoped<ScopeNames>();
        services.AddScoped<AccessService>();
        services.AddScoped<AuditLog>();
        services.AddScoped<AuditQueries>();
        services.AddScoped<AuthService>();
        services.AddScoped<MeService>();
        services.AddScoped<AccessAdministration>();
        services.AddScoped<PeopleDirectory>();
        services.AddScoped<PeopleAccess>();
        services.AddScoped<PeopleService>();
        services.AddSingleton<INoteRewriter, NoNoteRewriter>();
        services.AddScoped<EventsService>();
        services.AddScoped<CoursesService>();
        services.AddScoped<FinanceService>();
        services.AddScoped<PaymentWebhookProcessor>();
        services.AddScoped<SimulatorDriver>();
        services.AddScoped<MediaService>();
        services.AddScoped<ContentService>();
        services.AddOptions<ContentOptions>().BindConfiguration(ContentOptions.SectionName);
        services.AddOptions<FollowUpOptions>().BindConfiguration(FollowUpOptions.SectionName);

        return services;
    }
}
