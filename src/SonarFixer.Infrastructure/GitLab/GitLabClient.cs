using FluentResults;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Refit;
using SonarFixer.Application.Abstractions;
using SonarFixer.Application.Configuration;

namespace SonarFixer.Infrastructure.GitLab;

public sealed class GitLabClient(IGitLabApi api, IOptions<SonarFixerOptions> options, ILogger<GitLabClient> logger)
    : IGitLabClient
{
    public async Task<Result<string>> CreateMergeRequestAsync(
        string sourceBranch, string targetBranch, string title, string description, CancellationToken ct = default)
    {
        logger.LogInformation("Creating GitLab merge request {Source} -> {Target}", sourceBranch, targetBranch);
        try
        {
            var mr = await api.CreateMergeRequestAsync(
                options.Value.GitLabProjectId,
                new CreateMergeRequestBody(sourceBranch, targetBranch, title, description),
                ct);
            logger.LogInformation("Created merge request {Url}", mr.WebUrl);
            return Result.Ok(mr.WebUrl);
        }
        catch (ApiException ex)
        {
            logger.LogWarning(ex, "GitLab MR creation failed for branch {Source}", sourceBranch);
            return Result.Fail(new Error($"GitLab MR creation failed: {ex.Message}"));
        }
    }
}
