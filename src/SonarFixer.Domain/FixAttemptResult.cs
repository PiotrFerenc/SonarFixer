namespace SonarFixer.Domain;

public enum FixOutcome
{
    Applied,
    RevertedFixGenerationFailed,
    RevertedBuildFailed,
    RevertedTestsFailed,
    RevertedJudgeRejected
}

public sealed record JudgeVerdict(bool Passed, string Reasoning);

public sealed record FixAttemptResult(
    VulnerabilityIssue Issue,
    FixOutcome Outcome,
    string? CommitSha,
    string? FailureDetail);
