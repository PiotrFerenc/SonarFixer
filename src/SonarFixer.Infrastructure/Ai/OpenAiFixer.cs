using FluentResults;
using Microsoft.Extensions.Logging;
using OpenAI.Chat;
using SonarFixer.Application.Abstractions;
using SonarFixer.Domain;

namespace SonarFixer.Infrastructure.Ai;

public sealed class OpenAiFixer(ChatClient chatClient, ILogger<OpenAiFixer> logger) : IAiFixer
{
    public async Task<Result<string>> GenerateFixAsync(
        VulnerabilityIssue issue, string originalFileContent, CancellationToken ct = default)
    {
        logger.LogInformation(
            "Generating fix for {RuleKey} in {ComponentPath}:{Line}", issue.RuleKey, issue.ComponentPath, issue.Line);

        var prompt = $"""
            Jesteś ekspertem C#/.NET naprawiającym podatności zgłoszone przez SonarQube.

            Reguła: {issue.RuleKey}
            Opis: {issue.Message}
            Plik: {issue.ComponentPath}, linia: {issue.Line}

            Napraw WYŁĄCZNIE tę podatność, nie zmieniaj niczego innego w pliku.
            Zwróć wyłącznie pełną, poprawioną zawartość pliku - bez markdown, bez komentarzy wyjaśniających, bez ```.

            Oryginalna zawartość pliku:
            {originalFileContent}
            """;

        try
        {
            var completion = await chatClient.CompleteChatAsync([new UserChatMessage(prompt)], cancellationToken: ct);
            return Result.Ok(completion.Value.Content[0].Text);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "AI fix generation failed for {RuleKey} in {ComponentPath}", issue.RuleKey, issue.ComponentPath);
            return Result.Fail(new Error($"AI fix generation failed: {ex.Message}"));
        }
    }
}
