using System.Text.Json.Serialization;

namespace SonarFixer.Infrastructure.Sonar;

public sealed record SonarIssuesSearchResponse(
    [property: JsonPropertyName("issues")] IReadOnlyList<SonarIssueDto> Issues);

public sealed record SonarIssueDto(
    [property: JsonPropertyName("key")] string Key,
    [property: JsonPropertyName("rule")] string Rule,
    [property: JsonPropertyName("severity")] string Severity,
    [property: JsonPropertyName("message")] string Message,
    [property: JsonPropertyName("component")] string Component,
    [property: JsonPropertyName("line")] int? Line);
