using FluentResults;
using LibGit2Sharp;
using LibGit2Sharp.Handlers;
using Microsoft.Extensions.Options;
using SonarFixer.Application.Abstractions;
using SonarFixer.Application.Configuration;

namespace SonarFixer.Infrastructure.Git;

public sealed class GitService(IOptions<SonarFixerOptions> options) : IGitService
{
    // ponytail: GitLab PAT auth over HTTPS uses "oauth2" as username by convention, password = token.
    private CredentialsHandler Credentials => (_, _, _) =>
        new UsernamePasswordCredentials { Username = "oauth2", Password = options.Value.GitLabToken };

    public Task<Result> CloneOrUpdateAsync(string repoUrl, string workDir, CancellationToken ct = default)
    {
        try
        {
            if (Repository.IsValid(workDir))
            {
                using var repo = new Repository(workDir);
                Commands.Fetch(repo, "origin", [], new FetchOptions { CredentialsProvider = Credentials }, null);
            }
            else
            {
                Repository.Clone(repoUrl, workDir, new CloneOptions
                {
                    FetchOptions = { CredentialsProvider = Credentials }
                });
            }

            return Task.FromResult(Result.Ok());
        }
        catch (Exception ex)
        {
            return Task.FromResult(Result.Fail(new Error($"Clone/fetch failed: {ex.Message}")));
        }
    }

    public Result CreateBranch(string workDir, string branchName, string fromBranch)
    {
        try
        {
            using var repo = new Repository(workDir);
            var baseBranch = repo.Branches[$"origin/{fromBranch}"] ?? repo.Branches[fromBranch]
                ?? throw new InvalidOperationException($"Base branch '{fromBranch}' not found");

            var branch = repo.Branches[branchName] ?? repo.CreateBranch(branchName, baseBranch.Tip);
            Commands.Checkout(repo, branch);
            return Result.Ok();
        }
        catch (Exception ex)
        {
            return Result.Fail(new Error($"Branch creation failed: {ex.Message}"));
        }
    }

    public Result<string> Commit(string workDir, string message)
    {
        try
        {
            using var repo = new Repository(workDir);
            Commands.Stage(repo, "*");
            var signature = new Signature("SonarFixer Bot", "sonarfixer@bot.local", DateTimeOffset.Now);
            var commit = repo.Commit(message, signature, signature);
            return Result.Ok(commit.Sha);
        }
        catch (Exception ex)
        {
            return Result.Fail(new Error($"Commit failed: {ex.Message}"));
        }
    }

    public Result Revert(string workDir, string commitSha)
    {
        try
        {
            using var repo = new Repository(workDir);
            var commit = repo.Lookup<Commit>(commitSha)
                ?? throw new InvalidOperationException($"Commit '{commitSha}' not found");
            var signature = repo.Config.BuildSignature(DateTimeOffset.Now);
            repo.Revert(commit, signature, new RevertOptions());
            return Result.Ok();
        }
        catch (Exception ex)
        {
            return Result.Fail(new Error($"Revert failed: {ex.Message}"));
        }
    }

    public Task<Result> PushAsync(string workDir, string branchName, CancellationToken ct = default)
    {
        try
        {
            using var repo = new Repository(workDir);
            var branch = repo.Branches[branchName]
                ?? throw new InvalidOperationException($"Branch '{branchName}' not found");
            repo.Network.Push(branch, new PushOptions { CredentialsProvider = Credentials });
            return Task.FromResult(Result.Ok());
        }
        catch (Exception ex)
        {
            return Task.FromResult(Result.Fail(new Error($"Push failed: {ex.Message}")));
        }
    }

    public string ReadFile(string workDir, string relativePath) =>
        File.ReadAllText(Path.Combine(workDir, relativePath));

    public void WriteFile(string workDir, string relativePath, string content) =>
        File.WriteAllText(Path.Combine(workDir, relativePath), content);
}
