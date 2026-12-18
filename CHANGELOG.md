# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

### Changed

### Deprecated

### Removed

### Fixed

### Security

## [0.9.1] - 2026-12-17

### Fixed

- Automatic command registration now skips a command class already registered with `[Subcommand]` by its type, so an explicit `[Subcommand]` on a multi-word command no longer crashes startup, and two command classes that resolve to the same name now fail at startup with an error naming both instead of one being dropped silently. (#787)
- `--cli-contract`: the `cli-surface` manifest is now written with LF line endings on every OS, and `check-cli-contract.sh` ignores CR line endings, so a baseline refreshed on Windows no longer reports every line as drift on Linux CI. (#792)
- `cwconsole -n My-App` (any name with a dash, space or leading digit) now generates companion test and benchmark projects that build and see the app's internals, sets `RootNamespace` so `cwsubcmd`/`cwsubcmdetl` emit `namespace My_App.Command;`, and uses the project name as written for the root command name and the log file name. (#786)
- `cwsubcmdetl` now adds Wolfgang.Etl.Abstractions and Polly.Core at the versions the template is built and tested against (0.29.0 and 8.9.1) instead of the latest, so a later breaking Abstractions release no longer leaves a freshly generated command that fails to compile. (#817)
- Generated `cwconsole` and `cwconsole-aot` projects reference `Microsoft.Extensions.Hosting` 11.0.1 (and `Microsoft.Extensions.Configuration.Binder` 11.0.1), so restore no longer fails on the `System.Text.Json` 11.0.0 security advisory (GHSA-jhxf-6qff-p2jg). (#754)
- `--health-check`: the `health` command no longer creates or probes a `logs` directory when no Serilog file sink is configured (it passes with "No file sink configured"), and it now finds a file sink nested in a wrapper sink such as Async. (#793)
- `cwconsole` and `cwconsole-aot`: an author or description containing `$(...)`, `@(...)` or `%xx` now reaches the built assembly unchanged; the values are MSBuild-escaped in the generated csproj as well as XML-encoded. (#804)
- Generated commands (`cwconsole`'s sample and health commands, `cwsubcmd`, `cwsubcmdetl`) report exit code 12 (Canceled) only when the command's own cancellation token was cancelled; an `OperationCanceledException` from anything else, such as an `HttpClient` timeout, is now logged as an error and exits 11. (#788)
- Generated `cwconsole` projects no longer contain a `Compile Remove="Program.TopLevel.cs"` block (and its comment) for a file that is never generated. (#802)

### Documentation

- Instructions corrections: `cwconsole-aot` says to resolve services before `SetAction` (as its Program.cs does), `cwconsole` no longer calls response-file support something you would enable (it is on by default), and the containerizing section notes that the default relative File sink path may not be writable as the image's non-root user. (#801)
- `cwsubcmdetl --resilience`: `ResilienceOptions` no longer says `MaxRetryAttempts` 0 disables retries (Polly requires at least 1; the doc says how to drop the retry instead), and its Program.cs TODO now gives the `using` the binding line needs to compile. (#789)

### Internal

- Generated projects now reference System.CommandLine 3.0.1 (AOT template) and Microsoft.NET.Test.Sdk 18.13.0, and the ETL subcommand template is built and smoke-tested against Wolfgang.Etl.Abstractions 0.29.0. (#755)

## [0.9.0] - 2026-12-07

### Breaking changes

- `cwconsole` and `cwconsole-aot` now generate a `net10.0` project, and `--framework` accepts only `net10.0` (the `net8.0` and `net9.0` choices are removed): the Microsoft.Extensions and Serilog 11.0 packages the templates reference do not support net8.0 or net9.0. Generating a project now needs the .NET 10.0 SDK or later. (#639)

### Added

- Generated `cwconsole` and `cwconsole-aot` apps now ship a `BannedSymbols.txt` wired into `Microsoft.CodeAnalysis.BannedApiAnalyzers`, so blocking and obsolete APIs (`Task.Wait`, `.Result`, `Thread.Sleep`, sync `File.*`, `WebClient`, `BinaryFormatter`, `DateTime.Now`, ...) are RS0030 build errors in Release instead of review guidelines. (#526)
- `dotnet new cwsubcmdetl --resilience` wraps the generated ETL command's extract/transform/load pass in a Polly pipeline (retry with exponential backoff, circuit breaker, per-attempt timeout) configured from a `Resilience` section in `AppSettings.json`, and adds `Polly.Core` to the project; the default output is unchanged. (#527)
- `cwsubcmdetl --resilience --skip-resilience-options` generates a second (or later) resilient ETL command that reuses the existing `ResilienceOptions.cs` instead of being refused (exit 73) or overwriting it with `--force`; `ResilienceOptions` no longer names one command in its doc comment. (#734)
- Releases now publish `SHA256SUMS.txt` (package and per-entry hashes) and `BUILD-MANIFEST.txt` (SDK, runner image, commit), both covered by the build-provenance attestation; `docs/REPRODUCIBLE-BUILD.md` shows how to rebuild a tag and compare. This is the first release a consumer can verify that way. (#607)

### Fixed

- `cwconsole-aot`: the generated app no longer passes its command line to the host builder, so `-n=value` no longer crashes with a `FormatException` and CLI options are no longer copied into configuration (where `--environment` and similar names changed host behaviour). (#729)
- The `ReadMe.md` generated by `cwconsole-aot` is now headed with the project name, with the `--description` text below it, as `cwconsole` does. (#665)
- The `cwconsole-aot` template now copies `appsettings.json` to the output on case-sensitive filesystems (the csproj item was spelled `AppSettings.json`), starts and stops the generic host around the command so registered `IHostedService`s run, and ships the same analyzer and `Microsoft.Extensions.Hosting` versions as `cwconsole`. (#515)
- Apps generated by `cwconsole-aot` now load `appsettings.json` from the folder holding the binary instead of the current directory, so running one from another folder no longer silently falls back to default settings. (#526)
- The `--cli-contract` workflow now pins `actions/checkout` and `actions/setup-dotnet` by SHA and installs the SDK matching the chosen `--framework` (e.g. `10.0.x` for `net10.0`); the check scripts build explicitly so compiler errors are shown, and `cli-surface --output` writes the baseline atomically. (#516)
- Generated apps now set `<Version>0.1.0</Version>` instead of `<PackageVersion>`, so `--version` and the logged `Version` property report 0.1.0 rather than 1.0.0 (cwconsole and cwconsole-aot). (#540)
- Template text parameters are now escaped for where they land: `--param:author` (`-au`) and `--description` are XML-encoded in the generated csproj (so `&` or `<` no longer break it), and `cwsubcmd` / `cwsubcmdetl` escape `"` and `\` in `--description` and `--alternative-name` so the generated command compiles. (#731)
- `cwsubcmdetl`: `ExecuteEtlAsync` now takes the cancellable ETL abstractions and forwards the command's `CancellationToken` to extract, transform and load (with `--resilience`, the per-attempt token Polly passes), so Ctrl+C, host shutdown or an attempt timeout stops a running pass. Code that passes an extractor/transformer/loader implementing only the non-cancellable interfaces must implement the cancellable ones (the ETL base classes already do). (#733)
- The `cli-contract.yml` workflow generated by `cwconsole --cli-contract` now checks out with `persist-credentials: false` and uses `actions/setup-dotnet` v6.1.0, the pin the rest of the repository uses; Dependabot now watches it and the three companion projects. (#676)
- Visual Studio's New Project dialog now offers all seven `cwconsole` opt-in options (health check, unit tests, integration tests, benchmarks, CLI contract, OpenTelemetry, top-level statements), and `cwconsole-aot` gets an `ide.host.json`, a template icon and a package icon like the other templates. (#674)
- With `--otel`, the OpenTelemetry console exporters are now off by default (set `OpenTelemetry:ConsoleExporter` to `true` to enable them), so telemetry no longer lands on stdout after `health --json` or `cli-surface` output; `AppSettings.Development.json` and `AppSettings.Production.json` now carry the `OpenTelemetry` section too. (#671)
- The NuGet packages no longer ask you to accept their MIT licence when you install them. (#546)
- Running a generated app with no arguments now prints help and exits 0 instead of exiting 10 with "Unsupported type on OnExecute": the root command handler takes `ILogger<Program>`, which the host registers. (#539)
- Generated apps now actually enrich log events with `EnvironmentName` (the `Serilog.Enrichers.Environment` package was missing, so the configured enricher was a silent no-op), `WithExceptionDetails` is wired up so the already-referenced `Serilog.Exceptions` adds structured exception detail, the `Properties.Application` setting lives under `Serilog` with the project name substituted, the `Version` log property matches `--version`, all three config files log to `logs/<AppName>-.log`, and the `System.Configuration.ConfigurationManager` package is no longer referenced (a missing config section throws `InvalidOperationException`). (#519)
- Generated apps keep stdout for command output: Serilog and the AOT console logger now write to stderr, command templates print only the error message to stderr instead of the full exception to stdout, cancellation returns `ExitCode.Canceled` from every command and entry point, and a missing `DOTNET_ENVIRONMENT` surfaces as an `InvalidOperationException` instead of `Environment.FailFast`. (#518)
- `cwsubcmd` and `cwsubcmdetl` now apply `--alternative-name`: when it is given, the generated command has `Name = "<value>",`; without it the commented-out hint is kept (and now compiles when uncommented). (#666)
- `cwsubcmd` and `cwsubcmdetl` now name the class and file from `-n`/`--name` (for example `dotnet new cwsubcmd -n Report` creates `Report.cs` with `class Report`); `--ClassName` still works and wins when both are given, and with neither the defaults stay `SubCommand` / `EtlSubCommand`. (#667)
- Generated console apps no longer carry this repository's package metadata (`RepositoryUrl`, `PackageProjectUrl`, `Title`, `PackageIcon`, `PackageTags`) or a `Compile Remove` for `Program.TopLevel.cs` in the `--top-level` variant; the `sample` launch profile now names `AppSettings.json`; the Visual Studio template icons resolve; and the ETL sub-command pack no longer declares NuGet dependencies. (#522)
- Generated projects no longer carry BOMs, trailing whitespace, missing final newlines, block-scoped namespaces or mixed csproj indentation that `dotnet format` would churn on first run; the sample unit tests now exercise `AutoRegisterCommandsConvention.DeriveName` instead of re-asserting exit-code constants. (#524)
- `--top-level --otel` now registers OpenTelemetry (`ConfigureApplicationTelemetry()`) in the top-level `Program.cs` exactly like the Main-based entry point, so spans and metrics are no longer silently dropped; the PR smoke matrix and the snapshot test now also generate, build and run an app with every opt-in option enabled. (#517)
- An exception that escapes a command in a generated `cwconsole` app is now logged as a Fatal event (with its stack trace) to every configured Serilog sink: the entry point now owns the static `Log.Logger`, so it is no longer closed by the host before the top-level handlers run. (#661)
- In a generated `cwconsole` app an unrecognised command or argument now exits with the new `ExitCode.UsageError` (1), the same code CommandLineUtils returns for a failed validation attribute, instead of exiting 10 as an unhandled exception and logging a Fatal event. (#672)

### Documentation

- `cwconsole --cli-contract`: the generated workflow and `cli-contract/README.md` now say the workflow only runs when the project is at the repository root, and show how to move it and set the working directory when it is not. (#727)
- Generated `cwconsole` comments now match the code: the `--otel` sample span comment (console exporter is opt-in), the `FromLogContext` enricher comment, the `AddConvention` instruction for `--top-level` projects, and Instructions.md explains how to pass a response file (`@file.rsp`) and where its parsing mode is set. (#726)
- The generated `Instructions.md` renders its TIP and NOTE callouts as GitHub alert blocks, shows the `[Argument]` example with `required` string properties (so pasting it builds under nullable + warnings-as-errors), and describes the four `launchSettings.json` profiles the template actually ships. (#525)
- The generated `Instructions.md` no longer says that removing a sink from Serilog `Using` disables it (remove its `WriteTo` entry instead), lists the four shipped `Using` entries, and states that the project targets `net10.0`. (#662)
- The `ResilienceOptions` generated by `cwsubcmdetl --resilience` now explains that, while the pipeline wraps the whole ETL pass, the circuit breaker only acts when `MaxRetryAttempts + 1` reaches `CircuitBreakerMinimumThroughput` (not the case with the defaults). (#670)
- Generated code comments and XML docs now match the code they describe: the program-name TODO no longer refers to a line that is already uncommented, and the `OnExecute`, extension-method and telemetry docs describe their actual parameters and behaviour. (#523)

### Internal

- Generated `cwconsole` and `cwconsole-aot` projects now reference Meziantou.Analyzer 3.0.344 and SonarAnalyzer.CSharp 10.38.0.16364. (#535, #550, #624, #637, #641, #701)
- Generated `cwconsole` and `cwconsole-aot` projects now reference Microsoft.Extensions.Hosting 11.0.0, and `cwconsole-aot` projects also reference Microsoft.Extensions.Configuration.Binder 11.0.0 and System.CommandLine 3.0.0. (#551, #570)
- Projects generated from `cwconsole` now reference Serilog 4.4.2, Serilog.Extensions.Hosting / Extensions.Logging / Settings.Configuration 11.0.1, Serilog.Sinks.Console 6.1.2 and Serilog.Sinks.File 8.0.0. (#624, #688, #701)
- `Framework/ConsoleColors.cs` in generated `cwconsole` projects uses the standard `dotnet format` layout, so `dotnet format --verify-no-changes` passes on a fresh project. (#728)
- The ETL subcommand template is now built and smoke-tested against Wolfgang.Etl.Abstractions 0.28.0. (#625)
- Generated `cwconsole` projects and companions no longer carry the `CS9057` suppression and the .NET 8 SDK comments left over from before the `net10.0` retarget, and the banned-API analyzer comment no longer describes a 3.3.4 pin. (#668)
- Generated `--otel` projects now reference OpenTelemetry.Extensions.Hosting, OpenTelemetry.Exporter.Console and OpenTelemetry.Exporter.OpenTelemetryProtocol 1.21.0. (#534)
- The template packages no longer ship their own pack project file and stray icon copies under `content/`; the template content itself is unchanged. (#673)
- Generated projects no longer reference System.Configuration.ConfigurationManager; #519 removed the package after this bump. (#552)
- Projects generated from `cwconsole` now reference BenchmarkDotNet 0.15.8, Microsoft.NET.Test.Sdk 18.12.0 and xunit.runner.visualstudio 4.0.2 in their benchmark and test projects. (#688, #702)

## [0.8.0] - 2026-09-26

### Fixed

- The native-AOT template resolves its services before defining the command action, so the action no longer captures the disposable host. (#412)

### Internal

- Generated projects reference SonarAnalyzer.CSharp 10.34.0.3385, Microsoft.Extensions.Hosting 10.0.12 and System.Configuration.ConfigurationManager 10.0.12.
- Generated projects reference Roslynator.Analyzers 5.0.0 (from 4.16.0), OpenTelemetry.Extensions.Hosting and OpenTelemetry.Exporter.Console 1.19.1 (with `--otel`), and the ETL subcommand item template references Wolfgang.Etl.Abstractions 0.26.0 (from 0.23.3). (#416, #418, #420, and the direct Dependabot commits since v0.7.0)
- The generated OpenTelemetry extensions file no longer carries three unused `using` directives. (#413)
- Generated projects reference Meziantou.Analyzer 3.0.290; with `--otel`, OpenTelemetry.Exporter.OpenTelemetryProtocol 1.19.1 (matching the other OpenTelemetry packages). (#422)
- The console template pack project suppresses NU5110/NU5111 for `check-cli-contract.ps1`, which is template content rather than a NuGet install script, so it packs cleanly with warnings as errors. (#423)
- Generated projects carry comments marking the CLI option properties and the CLI-surface records as reflection- and serializer-driven, so analyzers stop reporting them as unused. (#411)

## [0.7.0] - 2026-08-24

Feature release across the template family. `Wolfgang.Template.Console` gains four opt-in generation options, and a **new** `Wolfgang.Template.Console.Aot` package ships the native-AOT `cwconsole-aot` template. All four packages are published at 0.7.0 (`Subcommand` and `ETL-SubCommand` carry no functional changes this cycle and are re-published to keep the family version aligned).

### Added
- **New package `Wolfgang.Template.Console.Aot`** — the `cwconsole-aot` template: a native-AOT-ready console app built on System.CommandLine, the generic host (DI + logging), and source-generated configuration binding; publishes as a small self-contained native executable via `dotnet publish -r <rid>`. (#211)
- `cwconsole --otel` — opt-in OpenTelemetry tracing + metrics (console exporter by default; set `OpenTelemetry:OtlpEndpoint` in AppSettings to also export via OTLP). (#124)
- `cwconsole --cli-contract` — a `cli-surface` subcommand that emits a deterministic JSON manifest of the app's CLI arguments, plus a baseline-diff script and CI workflow that fail on a breaking CLI change. (#285)
- `cwconsole --unit-tests` / `--integration-tests` / `--benchmarks` — scaffold companion xUnit unit-test, xUnit integration-test, and BenchmarkDotNet projects, each referencing the app via `InternalsVisibleTo`. (#22, #23, #24)
- `cwconsole --top-level` — generate a top-level-statements `Program.cs` (no explicit `Main`); the default keeps the classic entry point. (#118)

### Changed
- `SECURITY.md` gained a "Release path & compromise scope" appendix documenting the OIDC / Trusted-Publishing release path. (#219)

## [0.6.1] - 2026-08-23

_This release ships **`Wolfgang.Template.Console`** only. `Wolfgang.Template.Subcommand` and `Wolfgang.Template.ETL-SubCommand` remain at 0.6.0 — no changes in this cycle._

### Changed

- `SampleConfiguration.CommandTimeout` uses `init` instead of `set` — idiomatic
  record-immutability semantics; `Microsoft.Extensions.Configuration` binding is unaffected (#310, #318).
- Removed an unused `using ConsoleAppTemplate.Command;` from `Program.cs` (#310, #318).
- Analyzer dependency bumps in the generated project's csproj: `Meziantou.Analyzer`
  3.0.122 → 3.0.152 (#312), `Microsoft.Extensions.Hosting` 10.0.10 → 10.0.11 (#313),
  `Roslynator.Analyzers` 4.15.0 → 4.16.0 (#314), `SonarAnalyzer.CSharp`
  10.29.0.143774 → 10.32.0.713 (#315).

### Fixed

- File-scope `// ReSharper disable NotAccessedField.Compiler` on `Framework/ConsoleColors.cs`
  mirrors the existing csproj `<NoWarn>S1144</NoWarn>` for Sonar — the starter-helper palette
  is intentional scaffolding for the user's generated app to consume, but was flooding
  InspectCode with 38 false positives (#310, #318).

### Security

- OSSF Scorecard workflow now filters known won't-fix findings at the SARIF layer
  before code-scanning upload (`BranchProtectionID`, `CodeReviewID`, `CIIBestPracticesID`,
  `FuzzingID` whole-rule; `PinnedDependenciesID` `nugetCommand`/`pipCommand` sub-checks).
  The published Scorecard score is unaffected — only the Code Scanning tab is trimmed so
  real regressions stay visible (#310, #319).

## [0.6.0] - 2026-07-13

### Added

- Optional **`health` subcommand** (opt-in via `--health-check`) that validates runtime
  dependencies/configuration, with a `--json` flag for container health probes (#119).
- **Architecture Decision Records** under `docs/adr/` (#218), and a **migration guide**
  (`docs/MIGRATION.md`) for breaking template changes (#217).
- **STRIDE threat model** (`docs/THREAT-MODEL.md`) tying each threat to its control (#210).
- **Dependency license audit** — fails the build if the generated app's runtime graph pulls a
  non-permissive license (#216).
- **OSSF Scorecard** workflow uploading results to Code Scanning (#220).
- **SLSA build-provenance attestation** on the published packages (#206).
- **Workflow security audit** — a zizmor + actionlint gate over all workflows (#221) — and a
  **ReSharper InspectCode** check in PR CI (#235).
- **Reproducible-build verification** for the template packages (#214) and a **snapshot test**
  of the generated project output (#208).

### Changed

- **BREAKING:** the `--response-file` template parameter's choice values were shortened —
  `ParseArgsAsLineSeparated` → `LineSeparated`, `ParseArgsAsSpaceSeparated` → `SpaceSeparated`
  (default is now `LineSeparated`). Scripts/CI that pin the old values must update. See the
  [Migration Guide](docs/MIGRATION.md).
- Publishing now uses **NuGet Trusted Publishing (OIDC)** instead of a long-lived
  `NUGET_API_KEY` secret (#283).
- `pr.yaml` now triggers on **`pull_request`** (was `pull_request_target`) and drops the
  fork-safety apparatus that only applies to untrusted fork PRs (#278, [ADR 0005](docs/adr/0005-pr-trigger-pull-request.md)).
- All GitHub Actions are **SHA-pinned** (#221).

### Security

- Supply-chain hardening across the board: SHA-pinned actions, CycloneDX SBOM + SLSA
  attestation, permissive-only license audit, OSSF Scorecard, a zizmor/actionlint workflow
  audit, and OIDC publishing (no long-lived key to leak or rotate).

[Unreleased]: https://github.com/Chris-Wolfgang/console-app-template/compare/v0.9.0...HEAD
[0.9.0]: https://github.com/Chris-Wolfgang/console-app-template/compare/v0.8.0...v0.9.0
[0.8.0]: https://github.com/Chris-Wolfgang/console-app-template/compare/v0.7.0...v0.8.0
[0.7.0]: https://github.com/Chris-Wolfgang/console-app-template/compare/v0.6.1...v0.7.0
[0.6.1]: https://github.com/Chris-Wolfgang/console-app-template/compare/v0.6.0...v0.6.1
[0.6.0]: https://github.com/Chris-Wolfgang/console-app-template/compare/v0.5.0...v0.6.0
