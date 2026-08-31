using FluentResults;

namespace SonarFixer.Application.Abstractions;

public interface IGitService
{
    Task<Result> CloneOrUpdateAsync(string repoUrl, string workDir, CancellationToken ct = default);
    Result CreateBranch(string workDir, string branchName, string fromBranch);
    Result<string> Commit(string workDir, string message);
    Result Revert(string workDir, string commitSha);
    Task<Result> PushAsync(string workDir, string branchName, CancellationToken ct = default);
    string ReadFile(string workDir, string relativePath);
    void WriteFile(string workDir, string relativePath, string content);
}
