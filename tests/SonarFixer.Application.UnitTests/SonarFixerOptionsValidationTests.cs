using System.ComponentModel.DataAnnotations;
using AwesomeAssertions;
using SonarFixer.Application.Configuration;

namespace SonarFixer.Application.UnitTests;

public sealed class SonarFixerOptionsValidationTests
{
    private static SonarFixerOptions ValidOptions() => new()
    {
        SonarUrl = "https://sonar.example.com",
        SonarProjectKey = "key",
        GitLabBaseUrl = "https://gitlab.example.com",
        GitLabProjectId = "42",
        RepoUrl = "https://gitlab.example.com/group/repo.git",
        SonarToken = "sonar-token",
        GitLabToken = "gitlab-token",
        OpenAiApiKey = "openai-key"
    };

    private static bool TryValidate(SonarFixerOptions options, out List<ValidationResult> results)
    {
        results = [];
        return Validator.TryValidateObject(options, new ValidationContext(options), results, validateAllProperties: true);
    }

    [Fact]
    public void Validate_WithAllRequiredFieldsSet_Succeeds()
    {
        TryValidate(ValidOptions(), out _).Should().BeTrue();
    }

    [Fact]
    public void Validate_WithMissingSonarToken_Fails()
    {
        var options = ValidOptions();
        options.SonarToken = "";

        var isValid = TryValidate(options, out var results);

        isValid.Should().BeFalse();
        results.Should().ContainSingle(r => r.MemberNames.Contains(nameof(SonarFixerOptions.SonarToken)));
    }

    [Fact]
    public void Validate_WithMissingGitLabToken_Fails()
    {
        var options = ValidOptions();
        options.GitLabToken = "";

        var isValid = TryValidate(options, out var results);

        isValid.Should().BeFalse();
        results.Should().ContainSingle(r => r.MemberNames.Contains(nameof(SonarFixerOptions.GitLabToken)));
    }
}
