using AwesomeAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using SonarFixer.Infrastructure.Build;

namespace SonarFixer.Infrastructure.IntegrationTests.Build;

public sealed class BuildRunnerTests
{
    private static string FixtureDir => Path.Combine(FindRepoRoot(), "tests", "Fixtures", "SampleProject");

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "SonarFixer.slnx")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repo root (SonarFixer.slnx) not found");
    }

    [Fact]
    public async Task BuildAsync_OnValidProject_Succeeds()
    {
        var result = await new BuildRunner(NullLogger<BuildRunner>.Instance).BuildAsync(FixtureDir);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task TestAsync_OnValidProject_Succeeds()
    {
        var result = await new BuildRunner(NullLogger<BuildRunner>.Instance).TestAsync(FixtureDir);

        result.IsSuccess.Should().BeTrue();
    }
}
