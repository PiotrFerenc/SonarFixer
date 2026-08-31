using FluentResults;
using Microsoft.Extensions.Options;
using Refit;
using SonarFixer.Application.Abstractions;
using SonarFixer.Application.Configuration;

namespace SonarFixer.Infrastructure.GitLab;

public sealed class GitLabClient(IGitLabApi api, IOptions<SonarFixerOptions> options) : IGitLabClient
{
    public async Task<Result<string>> CreateMergeRequestAsync(
        string sourceBranch, string targetBranch, string title, string description, CancellationToken ct = default)
    {
        try
        {
            var mr = await api.CreateMergeRequestAsync(
                options.Value.GitLabProjectId,
                new CreateMergeRequestBody(sourceBranch, targetBranch, title, description),
                ct);
            return Result.Ok(mr.WebUrl);
        }
        catch (ApiException ex)
        {
            return Result.Fail(new Error($"GitLab MR creation failed: {ex.Message}"));
        }
    }
}
