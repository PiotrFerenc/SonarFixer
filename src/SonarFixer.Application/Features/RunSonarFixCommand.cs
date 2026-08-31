using System.Text;
using FluentResults;
using Mediator;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SonarFixer.Application.Abstractions;
using SonarFixer.Application.Configuration;
using SonarFixer.Domain;

namespace SonarFixer.Application.Features;

public sealed record RunSonarFixCommand(string WorkDir) : IRequest<Result<RunReport>>;

public sealed class RunSonarFixHandler(
    IMediator mediator,
    ISonarQubeClient sonarQubeClient,
    IGitService gitService,
    IGitLabClient gitLabClient,
    IOptions<SonarFixerOptions> options,
    ILogger<RunSonarFixHandler> logger) : IRequestHandler<RunSonarFixCommand, Result<RunReport>>
{
    public async ValueTask<Result<RunReport>> Handle(RunSonarFixCommand request, CancellationToken cancellationToken)
    {
        var opts = options.Value;
        var workDir = request.WorkDir;
        var report = new RunReport();

        var cloneResult = await gitService.CloneOrUpdateAsync(opts.RepoUrl, workDir, cancellationToken);
        if (cloneResult.IsFailed)
            return Result.Fail(cloneResult.Errors);

        var issuesResult = await sonarQubeClient.GetVulnerabilitiesAsync(opts.SonarProjectKey, cancellationToken);
        if (issuesResult.IsFailed)
            return Result.Fail(issuesResult.Errors);

        var groups = issuesResult.Value.GroupBy(i => i.RuleKey).ToList();
        logger.LogInformation("Processing {RuleCount} rule groups from {IssueCount} vulnerabilities",
            groups.Count, issuesResult.Value.Count);

        foreach (var group in groups)
        {
            var ruleKey = group.Key;
            var branchName = $"sonarfix/{ruleKey}";

            var branchResult = gitService.CreateBranch(workDir, branchName, opts.TargetBranch);
            if (branchResult.IsFailed)
            {
                logger.LogWarning("Skipping rule {RuleKey}: branch creation failed", ruleKey);
                continue;
            }

            foreach (var issue in group)
            {
                var attempt = await mediator.Send(new FixVulnerabilityCommand(issue, workDir), cancellationToken);
                report.Add(attempt);
            }

            var applied = report.AppliedForRule(ruleKey).ToList();
            if (applied.Count == 0)
            {
                logger.LogInformation("No fixes applied for rule {RuleKey}, skipping push/MR", ruleKey);
                continue;
            }

            var pushResult = await gitService.PushAsync(workDir, branchName, cancellationToken);
            if (pushResult.IsFailed)
            {
                logger.LogWarning("Skipping MR for rule {RuleKey}: push failed", ruleKey);
                continue;
            }

            var reverted = report.RevertedForRule(ruleKey).ToList();
            await gitLabClient.CreateMergeRequestAsync(
                branchName,
                opts.TargetBranch,
                $"SonarFixer: {ruleKey}",
                BuildMrDescription(applied, reverted),
                cancellationToken);
        }

        logger.LogInformation("Run finished: {Applied} applied, {Reverted} reverted",
            report.Attempts.Count(a => a.Outcome == FixOutcome.Applied),
            report.Attempts.Count(a => a.Outcome != FixOutcome.Applied));

        return Result.Ok(report);
    }

    private static string BuildMrDescription(
        IReadOnlyList<FixAttemptResult> applied, IReadOnlyList<FixAttemptResult> reverted)
    {
        var sb = new StringBuilder();
        sb.AppendLine("## Naprawione");
        foreach (var a in applied)
            sb.AppendLine($"- `{a.Issue.Key}` {a.Issue.Message} ({a.Issue.ComponentPath})");

        sb.AppendLine();
        sb.AppendLine("## Pominięte");
        foreach (var r in reverted)
            sb.AppendLine($"- `{r.Issue.Key}` {r.Issue.Message} — {r.Outcome}: {r.FailureDetail}");

        return sb.ToString();
    }
}
