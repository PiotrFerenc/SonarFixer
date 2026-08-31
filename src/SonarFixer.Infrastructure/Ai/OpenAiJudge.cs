using FluentResults;
using OpenAI.Chat;
using SonarFixer.Application.Abstractions;
using SonarFixer.Domain;

namespace SonarFixer.Infrastructure.Ai;

public sealed class OpenAiJudge(ChatClient chatClient) : IAiJudge
{
    public async Task<Result<JudgeVerdict>> EvaluateAsync(
        VulnerabilityIssue issue, string originalContent, string fixedContent, CancellationToken ct = default)
    {
        var diff = UnifiedDiffFormatter.Format(originalContent, fixedContent);

        var prompt = $"""
            Jesteś sędzią oceniającym poprawkę podatności SonarQube. Odpowiedz WYŁĄCZNIE w formacie:
            VERDICT: PASS albo FAIL
            REASON: <jedno zdanie uzasadnienia>

            Reguła: {issue.RuleKey}
            Opis podatności: {issue.Message}

            Diff (- usunięte, + dodane, spacja = bez zmian):
            {diff}

            Odrzuć (FAIL) jeśli: podatność nie została faktycznie usunięta, zmieniono zachowanie niezwiązane
            z podatnością, albo wprowadzono nową podatność.
            """;

        try
        {
            var completion = await chatClient.CompleteChatAsync([new UserChatMessage(prompt)], cancellationToken: ct);
            return Result.Ok(ParseVerdict(completion.Value.Content[0].Text));
        }
        catch (Exception ex)
        {
            return Result.Fail(new Error($"AI judge evaluation failed: {ex.Message}"));
        }
    }

    private static JudgeVerdict ParseVerdict(string text)
    {
        var passed = text.Contains("VERDICT: PASS", StringComparison.OrdinalIgnoreCase);
        var reasonLine = text.Split('\n')
            .FirstOrDefault(l => l.TrimStart().StartsWith("REASON:", StringComparison.OrdinalIgnoreCase));
        var reason = reasonLine?.Split(':', 2).ElementAtOrDefault(1)?.Trim() ?? text;
        return new JudgeVerdict(passed, reason);
    }
}
