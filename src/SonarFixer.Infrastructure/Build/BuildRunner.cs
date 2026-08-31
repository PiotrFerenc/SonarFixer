using System.Diagnostics;
using FluentResults;
using Microsoft.Extensions.Logging;
using SonarFixer.Application.Abstractions;

namespace SonarFixer.Infrastructure.Build;

public sealed class BuildRunner(ILogger<BuildRunner> logger) : IBuildRunner
{
    public Task<Result> BuildAsync(string workDir, CancellationToken ct = default) =>
        RunDotnetAsync(workDir, "build", ct);

    public Task<Result> TestAsync(string workDir, CancellationToken ct = default) =>
        RunDotnetAsync(workDir, "test", ct);

    private async Task<Result> RunDotnetAsync(string workDir, string arguments, CancellationToken ct)
    {
        logger.LogInformation("Running 'dotnet {Arguments}' in {WorkDir}", arguments, workDir);

        var psi = new ProcessStartInfo("dotnet", arguments)
        {
            WorkingDirectory = workDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };

        using var process = Process.Start(psi)
            ?? throw new InvalidOperationException("Failed to start dotnet process");

        var stdOutTask = process.StandardOutput.ReadToEndAsync(ct);
        var stdErrTask = process.StandardError.ReadToEndAsync(ct);
        await process.WaitForExitAsync(ct);
        var stdOut = await stdOutTask;
        var stdErr = await stdErrTask;

        if (process.ExitCode == 0)
        {
            logger.LogInformation("'dotnet {Arguments}' succeeded", arguments);
            return Result.Ok();
        }

        var detail = stdErr.Length > 0 ? stdErr : stdOut;
        logger.LogWarning("'dotnet {Arguments}' failed (exit {ExitCode}): {Detail}", arguments, process.ExitCode, detail);
        return Result.Fail(new Error($"dotnet {arguments} failed (exit {process.ExitCode}): {detail}"));
    }
}
