using System.CommandLine;
using Mediator;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SonarFixer.Application;
using SonarFixer.Application.Configuration;
using SonarFixer.Application.Features;
using SonarFixer.Infrastructure;

var workDirOption = new Option<string>("--work-dir")
{
    DefaultValueFactory = _ => Path.Combine(Path.GetTempPath(), "sonarfixer")
};

var rootCommand = new RootCommand("SonarFixer - automatyczna naprawa podatności SonarQube")
{
    workDirOption
};

rootCommand.SetAction(async (parseResult, ct) =>
{
    var workDir = parseResult.GetValue(workDirOption)!;

    var builder = Host.CreateApplicationBuilder();

    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);
    builder.Services.PostConfigure<SonarFixerOptions>(opts =>
    {
        opts.SonarToken = Environment.GetEnvironmentVariable("SONAR_TOKEN") ?? opts.SonarToken;
        opts.GitLabToken = Environment.GetEnvironmentVariable("GITLAB_TOKEN") ?? opts.GitLabToken;
        opts.OpenAiApiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY") ?? opts.OpenAiApiKey;
    });

    using var host = builder.Build();

    try
    {
        _ = host.Services.GetRequiredService<IOptions<SonarFixerOptions>>().Value;
    }
    catch (OptionsValidationException ex)
    {
        Console.Error.WriteLine("Błędna konfiguracja SonarFixer:");
        foreach (var failure in ex.Failures)
            Console.Error.WriteLine($"  - {failure}");
        return 1;
    }

    var mediator = host.Services.GetRequiredService<IMediator>();
    var result = await mediator.Send(new RunSonarFixCommand(workDir), ct);

    if (result.IsFailed)
    {
        Console.Error.WriteLine($"SonarFixer failed: {string.Join("; ", result.Errors.Select(e => e.Message))}");
        return 1;
    }

    foreach (var attempt in result.Value.Attempts)
        Console.WriteLine($"[{attempt.Outcome}] {attempt.Issue.Key} - {attempt.Issue.RuleKey} ({attempt.Issue.ComponentPath})");

    return 0;
});

return await rootCommand.Parse(args).InvokeAsync();
