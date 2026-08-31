using AwesomeAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Refit;
using SonarFixer.Application.Configuration;
using SonarFixer.Infrastructure.GitLab;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace SonarFixer.Infrastructure.IntegrationTests.GitLab;

public sealed class GitLabClientTests : IDisposable
{
    private readonly WireMockServer _server = WireMockServer.Start();

    [Fact]
    public async Task CreateMergeRequestAsync_PostsToGitLabApi_ReturnsWebUrl()
    {
        _server
            .Given(Request.Create().WithPath("/api/v4/projects/42/merge_requests").UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""{ "web_url": "https://gitlab.example.com/group/repo/-/merge_requests/1" }"""));

        var api = RestService.For<IGitLabApi>(_server.Url!);
        var options = Options.Create(new SonarFixerOptions
        {
            SonarUrl = "https://sonar.example.com",
            SonarProjectKey = "key",
            GitLabBaseUrl = _server.Url!,
            GitLabProjectId = "42",
            RepoUrl = "https://gitlab.example.com/group/repo.git"
        });
        var client = new GitLabClient(api, options, NullLogger<GitLabClient>.Instance);

        var result = await client.CreateMergeRequestAsync("sonarfix/rule", "main", "title", "description");

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be("https://gitlab.example.com/group/repo/-/merge_requests/1");
    }

    public void Dispose() => _server.Dispose();
}
