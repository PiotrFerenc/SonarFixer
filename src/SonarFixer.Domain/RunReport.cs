namespace SonarFixer.Domain;

public sealed class RunReport
{
    private readonly List<FixAttemptResult> _attempts = [];

    public IReadOnlyList<FixAttemptResult> Attempts => _attempts;

    public void Add(FixAttemptResult result) => _attempts.Add(result);

    public IEnumerable<FixAttemptResult> AppliedForRule(string ruleKey) =>
        _attempts.Where(a => a.Outcome == FixOutcome.Applied && a.Issue.RuleKey == ruleKey);

    public IEnumerable<FixAttemptResult> RevertedForRule(string ruleKey) =>
        _attempts.Where(a => a.Outcome != FixOutcome.Applied && a.Issue.RuleKey == ruleKey);
}
