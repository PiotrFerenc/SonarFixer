using FluentResults;
using SonarFixer.Domain;

namespace SonarFixer.Application.Abstractions;

public interface ISonarQubeClient
{
    Task<Result<IReadOnlyList<VulnerabilityIssue>>> GetVulnerabilitiesAsync(
        string projectKey, CancellationToken ct = default);
}
