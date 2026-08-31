using AwesomeAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Refit;
using SonarFixer.Domain;
using SonarFixer.Infrastructure.Sonar;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace SonarFixer.Infrastructure.IntegrationTests.Sonar;

public sealed class SonarQubeClientTests : IDisposable
{
    private readonly WireMockServer _server = WireMockServer.Start();

    [Fact]
    public async Task GetVulnerabilitiesAsync_ParsesSonarResponse_IntoDomainIssues()
    {
        _server
            .Given(Request.Create().WithPath("/api/issues/search").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""
                    {
                      "issues": [
                        {
                          "key": "issue-1",
                          "rule": "csharpsquid:S2077",
                          "severity": "CRITICAL",
                          "message": "SQL injection vulnerability",
                          "component": "my-project:src/Foo.cs",
                          "line": 10
                        }
                      ]
                    }
                    """));

        var api = RestService.For<ISonarQubeApi>(_server.Url!);
        var client = new SonarQubeClient(api, NullLogger<SonarQubeClient>.Instance);

        var result = await client.GetVulnerabilitiesAsync("my-project");

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().ContainSingle();
        result.Value[0].Should().BeEquivalentTo(new VulnerabilityIssue(
            "issue-1", "csharpsquid:S2077", VulnerabilitySeverity.Critical,
            "SQL injection vulnerability", "src/Foo.cs", 10));
    }

    public void Dispose() => _server.Dispose();
}
