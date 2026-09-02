# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

A .NET CLI tool that automatically fixes SonarQube vulnerabilities: clones a GitLab repo, fetches
vulnerabilities from the SonarQube API, groups them by rule, and for each issue asks an LLM (OpenAI) to
generate a fix. Every fix is a single commit that must pass `dotnet build`, `dotnet test`, and a second
LLM acting as a judge before it's kept — any failing step reverts just that one commit and processing
moves to the next issue. Rule-groups with at least one applied fix get pushed as a branch and opened as
a GitLab merge request.

## Commands

```bash
dotnet build                                            # build the whole solution (SonarFixer.slnx)
dotnet test                                              # run all unit + integration tests
dotnet test tests/SonarFixer.Application.UnitTests       # unit tests only
dotnet test tests/SonarFixer.Infrastructure.IntegrationTests  # integration tests only
dotnet test --filter "FullyQualifiedName~FixVulnerabilityHandlerTests"  # single test class
dotnet test --filter "DisplayName~Handle_WhenBuildFails_RevertsCommit"  # single test

cd src/SonarFixer.Cli && dotnet run -- --work-dir /tmp/sonarfixer --sonar-project my-key --branch main
```

Required env vars at runtime: `SONAR_TOKEN`, `GITLAB_TOKEN`, `OPENAI_API_KEY`. Config lives in
`src/SonarFixer.Cli/appsettings.json` (`SonarFixer` section) — missing/empty required fields fail fast
at startup with a printed list, not mid-run (see `SonarFixerOptions` DataAnnotations + `Program.cs`).

`tests/Fixtures/SampleProject` is a standalone xUnit project **deliberately not added to
`SonarFixer.slnx`** — it exists only so `SonarFixer.Infrastructure.IntegrationTests/Build/BuildRunnerTests.cs`
can run a real `dotnet build`/`dotnet test` against something. Build/test it directly if you need to:
`dotnet build tests/Fixtures/SampleProject`.

## Architecture

Clean Architecture, four projects under `src/`, dependencies point inward:

- **`SonarFixer.Domain`** — plain records/enums (`VulnerabilityIssue`, `FixOutcome`, `JudgeVerdict`,
  `FixAttemptResult`, `RunReport`). No dependencies.
- **`SonarFixer.Application`** — ports (interfaces) in `Abstractions/`, and the two Mediator handlers in
  `Features/`:
  - `RunSonarFixCommand`/`RunSonarFixHandler` — the top-level orchestrator: clone → group issues by
    `RuleKey` → per group create branch `sonarfix/{ruleKey}` → send `FixVulnerabilityCommand` per issue
    → push + open MR if anything in the group was applied.
  - `FixVulnerabilityCommand`/`FixVulnerabilityHandler` — the per-issue pipeline: AI fix → write file →
    commit → build → test → AI judge → revert-that-one-commit on any failure.
  Uses `FluentResults` (`Result`/`Result<T>`) everywhere instead of exceptions for expected failures.
  `SonarFixerOptions` (bound from config in Infrastructure, validated via DataAnnotations) lives here.
- **`SonarFixer.Infrastructure`** — implements the Application ports:
  - `Sonar/`, `GitLab/` — Refit HTTP clients with per-client auth `DelegatingHandler`s and
    `AddStandardResilienceHandler()` (Polly v8 retry/circuit-breaker/timeout) wired in
    `DependencyInjection.cs`.
  - `Git/GitService.cs` — LibGit2Sharp: clone/fetch, branch, commit, revert, push (GitLab PAT auth via
    `oauth2` username convention).
  - `Build/BuildRunner.cs` — shells out to `dotnet build`/`dotnet test` as subprocesses.
  - `Ai/OpenAiFixer.cs`, `Ai/OpenAiJudge.cs` — OpenAI SDK (`ChatClient`) calls; the judge is given a real
    unified diff (`Ai/UnifiedDiffFormatter.cs`, via DiffPlex) rather than two full-file blocks.
- **`SonarFixer.Cli`** — `System.CommandLine` + generic `Host`. Composes DI (`AddApplication` +
  `AddInfrastructure`), eagerly touches `IOptions<SonarFixerOptions>.Value` right after building the
  host so config errors surface immediately, then sends `RunSonarFixCommand`.

### Notable gotchas / decisions baked into the code

- **Solution file is `SonarFixer.slnx`** (new XML solution format), not `.sln`.
- **`Mediator`** here is the martinothamar source-generator package (namespace `Mediator`,
  `Mediator.SourceGenerator`), *not* MediatR — same `IRequest`/`IRequestHandler` shape, no reflection.
- **`AwesomeAssertions`**, not FluentAssertions — FluentAssertions v8+ requires a commercial license;
  AwesomeAssertions is the drop-in free fork, same `.Should()` API.
- **Refit 15+ needs the separate `Refit.Reflection` package** or `AddRefitClient`/`RestService.For` throw
  `NotSupportedException` at runtime (only caught by actually running the CLI, not by `dotnet build`).
  Both `SonarFixer.Infrastructure` and `SonarFixer.Infrastructure.IntegrationTests` reference it.
- Secrets (`SonarToken`, `GitLabToken`, `OpenAiApiKey`) are never read from `appsettings.json` — they're
  injected via `PostConfigure<SonarFixerOptions>` from env vars in `Program.cs`. The CLI's
  `--sonar-project`/`--branch` overrides go through the same `PostConfigure` block.
- Config validation is fail-fast: `services.AddOptions<SonarFixerOptions>().Bind(...).ValidateDataAnnotations()`
  in `Infrastructure/DependencyInjection.cs`, triggered by touching `.Value` once in `Program.cs`.

## CI/CD

`.github/workflows/release.yml` — on pushing a tag matching `v*`, packages the whole repo via
`git archive` (so `.git`/gitignored `bin`/`obj` are excluded for free) into a zip and attaches it to a
GitHub Release via `gh release create`. Deliberately has no `dotnet build`/`test`/`restore` step.
