using System.Text;
using DiffPlex.DiffBuilder;
using DiffPlex.DiffBuilder.Model;

namespace SonarFixer.Infrastructure.Ai;

public static class UnifiedDiffFormatter
{
    public static string Format(string oldText, string newText)
    {
        var diff = InlineDiffBuilder.Diff(oldText, newText);
        var sb = new StringBuilder();

        foreach (var line in diff.Lines)
        {
            var prefix = line.Type switch
            {
                ChangeType.Inserted => "+ ",
                ChangeType.Deleted => "- ",
                _ => "  "
            };
            sb.AppendLine(prefix + line.Text);
        }

        return sb.ToString();
    }
}
