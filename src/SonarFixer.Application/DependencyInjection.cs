using Microsoft.Extensions.DependencyInjection;

namespace SonarFixer.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediator();
        return services;
    }
}
