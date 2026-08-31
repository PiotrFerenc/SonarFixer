using AwesomeAssertions;
using SonarFixer.Infrastructure.Ai;

namespace SonarFixer.Infrastructure.IntegrationTests.Ai;

public sealed class UnifiedDiffFormatterTests
{
    [Fact]
    public void Format_MarksChangedAndUnchangedLines()
    {
        var oldText = "line1\nline2\nline3";
        var newText = "line1\nline2-changed\nline3";

        var diff = UnifiedDiffFormatter.Format(oldText, newText);

        diff.Should().Contain("  line1");
        diff.Should().Contain("- line2");
        diff.Should().Contain("+ line2-changed");
        diff.Should().Contain("  line3");
    }
}
