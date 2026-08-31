using FluentResults;
using Microsoft.Extensions.Logging;
using Refit;
using SonarFixer.Application.Abstractions;
using SonarFixer.Domain;

namespace SonarFixer.Infrastructure.Sonar;

public sealed class SonarQubeClient(ISonarQubeApi api, ILogger<SonarQubeClient> logger) : ISonarQubeClient
{
    public async Task<Result<IReadOnlyList<VulnerabilityIssue>>> GetVulnerabilitiesAsync(
        string projectKey, CancellationToken ct = default)
    {
        logger.LogInformation("Fetching vulnerabilities for SonarQube project {ProjectKey}", projectKey);
        try
        {
            var response = await api.SearchIssuesAsync(projectKey, "VULNERABILITY", 500, ct);
            IReadOnlyList<VulnerabilityIssue> issues = response.Issues.Select(ToDomain).ToList();
            logger.LogInformation("Found {Count} vulnerabilities for project {ProjectKey}", issues.Count, projectKey);
            return Result.Ok(issues);
        }
        catch (ApiException ex)
        {
            logger.LogWarning(ex, "SonarQube API call failed for project {ProjectKey}", projectKey);
            return Result.Fail(new Error($"SonarQube API call failed: {ex.Message}"));
        }
    }

    private static VulnerabilityIssue ToDomain(SonarIssueDto dto) => new(
        dto.Key,
        dto.Rule,
        MapSeverity(dto.Severity),
        dto.Message,
        StripProjectPrefix(dto.Component),
        dto.Line ?? 0);

    private static string StripProjectPrefix(string component)
    {
        var idx = component.IndexOf(':');
        return idx >= 0 ? component[(idx + 1)..] : component;
    }

    private static VulnerabilitySeverity MapSeverity(string severity) => severity switch
    {
        "INFO" => VulnerabilitySeverity.Info,
        "MINOR" => VulnerabilitySeverity.Minor,
        "MAJOR" => VulnerabilitySeverity.Major,
        "CRITICAL" => VulnerabilitySeverity.Critical,
        "BLOCKER" => VulnerabilitySeverity.Blocker,
        _ => VulnerabilitySeverity.Info
    };
}
