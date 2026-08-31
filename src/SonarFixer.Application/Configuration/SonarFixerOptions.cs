using System.ComponentModel.DataAnnotations;

namespace SonarFixer.Application.Configuration;

public sealed class SonarFixerOptions
{
    public const string SectionName = "SonarFixer";

    [Required(AllowEmptyStrings = false)]
    public required string SonarUrl { get; init; }

    [Required(AllowEmptyStrings = false)]
    public required string SonarProjectKey { get; init; }

    [Required(AllowEmptyStrings = false)]
    public required string GitLabBaseUrl { get; init; }

    [Required(AllowEmptyStrings = false)]
    public required string GitLabProjectId { get; init; }

    [Required(AllowEmptyStrings = false)]
    public required string RepoUrl { get; init; }

    public string TargetBranch { get; init; } = "main";
    public string OpenAiModel { get; init; } = "gpt-5";

    // ponytail: read from env vars in Program.cs PostConfigure, not from appsettings.json (secrets stay out of git)
    [Required(AllowEmptyStrings = false)]
    public string SonarToken { get; set; } = "";

    [Required(AllowEmptyStrings = false)]
    public string GitLabToken { get; set; } = "";

    [Required(AllowEmptyStrings = false)]
    public string OpenAiApiKey { get; set; } = "";
}
