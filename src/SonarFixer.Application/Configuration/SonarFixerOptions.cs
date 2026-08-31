using System.ComponentModel.DataAnnotations;

namespace SonarFixer.Application.Configuration;

public sealed class SonarFixerOptions
{
    public const string SectionName = "SonarFixer";

    [Required(AllowEmptyStrings = false)]
    public required string SonarUrl { get; init; }

    // ponytail: set (not init) so Program.cs can override from --sonar-project
    [Required(AllowEmptyStrings = false)]
    public required string SonarProjectKey { get; set; }

    [Required(AllowEmptyStrings = false)]
    public required string GitLabBaseUrl { get; init; }

    [Required(AllowEmptyStrings = false)]
    public required string GitLabProjectId { get; init; }

    [Required(AllowEmptyStrings = false)]
    public required string RepoUrl { get; init; }

    // ponytail: set (not init) so Program.cs can override from --branch
    public string TargetBranch { get; set; } = "main";
    public string OpenAiModel { get; init; } = "gpt-5";

    public bool DeleteWorkDirAfterRun { get; init; } = false;

    // ponytail: read from env vars in Program.cs PostConfigure, not from appsettings.json (secrets stay out of git)
    [Required(AllowEmptyStrings = false)]
    public string SonarToken { get; set; } = "";

    [Required(AllowEmptyStrings = false)]
    public string GitLabToken { get; set; } = "";

    [Required(AllowEmptyStrings = false)]
    public string OpenAiApiKey { get; set; } = "";
}
