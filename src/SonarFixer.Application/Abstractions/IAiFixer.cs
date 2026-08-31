using FluentResults;
using SonarFixer.Domain;

namespace SonarFixer.Application.Abstractions;

public interface IAiFixer
{
    Task<Result<string>> GenerateFixAsync(
        VulnerabilityIssue issue, string originalFileContent, CancellationToken ct = default);
}
