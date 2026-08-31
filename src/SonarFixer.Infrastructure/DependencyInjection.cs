using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OpenAI.Chat;
using Refit;
using SonarFixer.Application.Abstractions;
using SonarFixer.Application.Configuration;
using SonarFixer.Infrastructure.Ai;
using SonarFixer.Infrastructure.Build;
using SonarFixer.Infrastructure.Git;
using SonarFixer.Infrastructure.GitLab;
using SonarFixer.Infrastructure.Sonar;

namespace SonarFixer.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<SonarFixerOptions>()
            .Bind(configuration.GetSection(SonarFixerOptions.SectionName))
            .ValidateDataAnnotations();

        services.AddTransient<SonarAuthHandler>();
        services.AddTransient<GitLabAuthHandler>();

        services.AddRefitClient<ISonarQubeApi>()
            .ConfigureHttpClient((sp, c) =>
                c.BaseAddress = new Uri(sp.GetRequiredService<IOptions<SonarFixerOptions>>().Value.SonarUrl))
            .AddHttpMessageHandler<SonarAuthHandler>()
            .AddStandardResilienceHandler();

        services.AddRefitClient<IGitLabApi>()
            .ConfigureHttpClient((sp, c) =>
                c.BaseAddress = new Uri(sp.GetRequiredService<IOptions<SonarFixerOptions>>().Value.GitLabBaseUrl))
            .AddHttpMessageHandler<GitLabAuthHandler>()
            .AddStandardResilienceHandler();

        services.AddSingleton(sp =>
        {
            var opts = sp.GetRequiredService<IOptions<SonarFixerOptions>>().Value;
            return new ChatClient(opts.OpenAiModel, opts.OpenAiApiKey);
        });

        services.AddSingleton<ISonarQubeClient, SonarQubeClient>();
        services.AddSingleton<IGitLabClient, GitLabClient>();
        services.AddSingleton<IGitService, GitService>();
        services.AddSingleton<IBuildRunner, BuildRunner>();
        services.AddSingleton<IAiFixer, OpenAiFixer>();
        services.AddSingleton<IAiJudge, OpenAiJudge>();

        return services;
    }
}
