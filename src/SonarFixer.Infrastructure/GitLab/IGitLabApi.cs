using System.Text.Json.Serialization;
using Refit;

namespace SonarFixer.Infrastructure.GitLab;

public interface IGitLabApi
{
    [Post("/api/v4/projects/{projectId}/merge_requests")]
    Task<GitLabMergeRequestDto> CreateMergeRequestAsync(
        string projectId, [Body] CreateMergeRequestBody body, CancellationToken ct = default);
}

public sealed record CreateMergeRequestBody(
    [property: JsonPropertyName("source_branch")] string SourceBranch,
    [property: JsonPropertyName("target_branch")] string TargetBranch,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("description")] string Description);

public sealed record GitLabMergeRequestDto(
    [property: JsonPropertyName("web_url")] string WebUrl);
