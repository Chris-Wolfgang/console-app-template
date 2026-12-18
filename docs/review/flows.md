# Review flow map — console-app-template

The thorough code review (`claude-sessions/standards/code-review.md`) uses this map. A **file pass** reads every file. A **flow pass** traces each flow below end to end, through every file it crosses, and checks the invariants listed against it. When a reviewer finds a flow that is missing, they add it here in the ledger PR.

This repo ships four `dotnet new` template packages, not a library. What a user gets is the generated project, so the template content (`src/*/Content/`) is reviewed as an area of its own: it is code that compiles only after instantiation. Everything else (pack projects, snapshot tests, CI, docs) is the second area.

## Areas

A file belongs to the first area whose pattern it matches.

| # | Area | Paths | Files | Lines (approx.) |
|---|---|---|---|---|
| 1 | template-content | `src/*/Content/` (template sources, `.template.config/`, and the generated project's own `BannedSymbols.txt`, tests, benchmarks, `cli-contract/` and `.github/workflows/cli-contract.yml`) | 61 | 4,500 |
| 2 | packs-tests-ci-docs | the rest of `src/` (`*.template.pack.csproj`, icons, `ConsoleAppTemplate.sln`), `tests/`, `benchmarks/`, `docfx_project/`, `docs/`, `changelog/`, root `*.md`, `LICENSE`, `.github/`, `scripts/`, `.githooks/`, `.config/`, and the root build and config files (`Directory.Build.props`, `.editorconfig`, `.globalconfig`, `BannedSymbols.txt`, `global.json`, `coverlet.runsettings`, `.gitleaks*`, `.gitattributes`, `.gitignore`, `.template-version`) | 98 | 12,100 |

## Invariants

| Id | Name | Meaning |
|---|---|---|
| I1 | generates-and-builds | Every template (`cwconsole`, `cwconsole-aot`, `cwsubcmd`, `cwsubcmdetl`) instantiates, restores and builds warning-free with its defaults and with every documented option combination; generated tests pass. |
| I2 | symbol-substitution | `sourceName`, `ClassName`, `alternative-name`, `description`, `author`, `version` and the derived `*-xml` / `*-cs` symbols are replaced everywhere and escaped for their target (XML in csproj, C# string literals); input with `&`, `<`, `"` or `\` cannot break the generated file. |
| I3 | option-conditionals | Each bool option (`HealthCheck`, `unit-tests`, `integration-tests`, `benchmarks`, `cli-contract`, `otel`, `top-level`, `resilience`, `skip-resilience-options`) adds or removes exactly the files and `#if` blocks it names in `template.json`; no option leaves a dangling reference. |
| I4 | namespace-detection | Item templates (`cwsubcmd`, `cwsubcmdetl`) pick up the host project's root namespace (`RootNamespaceBind`, `DefaultNamespaceFallback`) and the generated command is found by `AutoRegisterCommandsConvention` without manual registration (ADR 0002, ADR 0003). |
| I5 | exit-codes | The generated app returns the documented `ExitCode` values (`Success`, `UsageError`, `UnhandledException`, `ApplicationError`, `Canceled`); `OperationCanceledException` and unhandled exceptions are logged and mapped, and the logger is flushed on every path. |
| I6 | aot-safe | `cwconsole-aot` output publishes as native AOT with no trim or AOT warnings and runs. |
| I7 | snapshot-truthful | `tests/snapshots/*.manifest` match what the packed template generates, for defaults and all options; normalization (copyright year, binary hashing) hides nothing else. Goldens change only with an intended content change. |
| I8 | fail-closed | A CI or release gate that cannot evaluate fails instead of passing. Template smoke legs, the snapshot check and the release pack validation fail on any generation or build error. |
| I9 | untrusted-code | Jobs that run generated code skip forked PRs; the Dependabot snapshot refresh only pushes on top of a Dependabot-authored head. |

## Flows

| Id | Flow | Path | Invariants |
|---|---|---|---|
| F1 | Instantiate the console app | `dotnet new cwconsole` → `ConsoleAppTemplate/Content/.template.config/template.json` (+ `dotnetcli.host.json`, `ide.host.json`) → symbols and source modifiers → generated `ConsoleAppTemplate.csproj`, `Program.cs` or `Program.TopLevel.cs`, `AppSettings*.json`, `Instructions.md` post-action | I1 I2 I3 |
| F2 | Generated app run | `Program.Main` → `HostBuilder.AddConfigurationFile` (`ConfigurationFileMethod`) → Serilog → optional `ConfigureApplicationTelemetry` (`OpenTelemetryHostBuilderExtensions`, `Telemetry`) → `BindConfigSection<SampleConfiguration>` (`IServiceCollectionExtensions`) → `RunCommandLineApplicationAsync<Program>` → `AutoRegisterCommandsConvention.Apply` → `SampleCommand` / `HealthCommand` / `CliSurfaceCommand` → `ExitCode` | I5 I3 I4 |
| F3 | Generated project's own checks | `--unit-tests` (`AutoRegisterCommandsConventionTests`) / `--integration-tests` (`ConfigurationBindingTests`) / `--benchmarks` (`SampleBenchmarks`) / `--cli-contract` (`cli-contract/check-cli-contract.{sh,ps1}`, `cli-contract.yml`) | I1 I3 |
| F4 | Add a subcommand | `dotnet new cwsubcmd` / `cwsubcmdetl` in a generated project → `template.json` (`ClassName` → `ResolvedClassName`, namespace bind/fallback, `alternative-name`, `description`, `resilience`) → `SubCommandTemplate.cs` / `EtlSubCommandTemplate.cs` (+ `ResilienceOptions.cs`) → picked up by `AutoRegisterCommandsConvention` | I2 I3 I4 I1 |
| F5 | Native AOT template | `dotnet new cwconsole-aot` → `AotConsoleTemplate/Content` (`Program.cs`, `Services/Greeter`, `Model/SampleOptions`) → `dotnet publish -r linux-x64` native → run (`aot-smoke.yml`) | I6 I1 I2 |
| F6 | Packaging | `*.template.pack.csproj` (content include/exclude, icons, package metadata) → `dotnet pack` → `dotnet new install` → `release.yaml` (validate, pack and validate, docs, publish to NuGet, attach artifacts) | I1 I8 |
| F7 | Snapshot check | `tests/snapshots/snapshot.sh --check` → pack `cwconsole` → isolated `DOTNET_CLI_HOME` install → generate defaults and all options → normalized manifests → diff against `cwconsole.manifest` / `cwconsole-all-options.manifest` (`snapshot.yml`); package versions and action SHA pins are normalized before hashing, so Dependabot bumps leave the goldens unchanged (#604) | I7 I8 I9 |
| F8 | PR gate | `pr.yaml` (secrets scan, Detect .NET Projects, Build & Validate Templates, Template Smoke matrix across OS: install, instantiate with hostile symbol values, add every subcommand variant, build, all-options build and test; changelog fragment, InspectCode, DevSkim) → `scripts/build-pr.ps1` | I1 I2 I3 I4 I8 I9 |
| F9 | Other CI and tooling | Scheduled and supporting workflows (`semgrep.yaml`, `scorecard.yaml`, `actions-audit.yaml`, `license-audit.yaml`, `sbom.yaml`, `sourcelink.yaml`, `reproducible-build.yaml`, `stryker.yaml`, `benchmarks.yaml`, `docfx.yaml`, `security-alerts.yml`) and `scripts/` (`changelog.ps1`, `format.ps1`, `pin-actions.ps1`, `restack.ps1`, `security-alerts.ps1`, `tfm-parity.ps1`, `Setup-Labels.ps1`, `Validate-DocsDeploy.ps1`), `.githooks/pre-commit` | I8 |
