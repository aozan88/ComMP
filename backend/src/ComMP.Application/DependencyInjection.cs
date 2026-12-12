using ComMP.Application.Platform;
using Microsoft.Extensions.DependencyInjection;

namespace ComMP.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<GetSystemStatus>();
        return services;
    }
}
