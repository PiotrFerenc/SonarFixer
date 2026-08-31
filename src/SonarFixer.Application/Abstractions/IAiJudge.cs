using FluentResults;
using SonarFixer.Domain;

namespace SonarFixer.Application.Abstractions;

public interface IAiJudge
{
    Task<Result<JudgeVerdict>> EvaluateAsync(
        VulnerabilityIssue issue, string originalContent, string fixedContent, CancellationToken ct = default);
}
