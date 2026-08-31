using System.Diagnostics;
using FluentResults;
using SonarFixer.Application.Abstractions;

namespace SonarFixer.Infrastructure.Build;

public sealed class BuildRunner : IBuildRunner
{
    public Task<Result> BuildAsync(string workDir, CancellationToken ct = default) =>
        RunDotnetAsync(workDir, "build", ct);

    public Task<Result> TestAsync(string workDir, CancellationToken ct = default) =>
        RunDotnetAsync(workDir, "test", ct);

    private static async Task<Result> RunDotnetAsync(string workDir, string arguments, CancellationToken ct)
    {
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
            return Result.Ok();

        var detail = stdErr.Length > 0 ? stdErr : stdOut;
        return Result.Fail(new Error($"dotnet {arguments} failed (exit {process.ExitCode}): {detail}"));
    }
}
