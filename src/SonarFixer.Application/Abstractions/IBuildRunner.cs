using FluentResults;

namespace SonarFixer.Application.Abstractions;

public interface IBuildRunner
{
    Task<Result> BuildAsync(string workDir, CancellationToken ct = default);
    Task<Result> TestAsync(string workDir, CancellationToken ct = default);
}
