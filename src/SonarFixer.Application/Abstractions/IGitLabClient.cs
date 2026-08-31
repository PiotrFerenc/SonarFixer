using FluentResults;

namespace SonarFixer.Application.Abstractions;

public interface IGitLabClient
{
    Task<Result<string>> CreateMergeRequestAsync(
        string sourceBranch, string targetBranch, string title, string description, CancellationToken ct = default);
}
