# Third-Party Notices

Projects generated from the templates in this repository reference the following third-party packages. Each package is owned by its respective authors and licensed under its own terms; the licenses below are as published on NuGet at the time of writing.

## Wolfgang.Template.Console (`cwconsole`)

| Package | Purpose | License |
|---------|---------|---------|
| [McMaster.Extensions.CommandLineUtils](https://www.nuget.org/packages/McMaster.Extensions.CommandLineUtils) | Command-line parsing (commands, subcommands, options) | Apache-2.0 |
| [McMaster.Extensions.Hosting.CommandLine](https://www.nuget.org/packages/McMaster.Extensions.Hosting.CommandLine) | Generic-host integration for CommandLineUtils | Apache-2.0 |
| [Microsoft.Extensions.Hosting](https://www.nuget.org/packages/Microsoft.Extensions.Hosting) | Generic host, dependency injection, configuration | MIT |
| [Serilog](https://www.nuget.org/packages/Serilog) | Structured logging | Apache-2.0 |
| [Serilog.Enrichers.Environment](https://www.nuget.org/packages/Serilog.Enrichers.Environment) | Environment name / machine name / user name enrichers | Apache-2.0 |
| [Serilog.Exceptions](https://www.nuget.org/packages/Serilog.Exceptions) | Exception detail enrichment | MIT |
| [Serilog.Extensions.Hosting](https://www.nuget.org/packages/Serilog.Extensions.Hosting) | Serilog ↔ generic host integration | Apache-2.0 |
| [Serilog.Extensions.Logging](https://www.nuget.org/packages/Serilog.Extensions.Logging) | Serilog provider for Microsoft.Extensions.Logging | Apache-2.0 |
| [Serilog.Settings.Configuration](https://www.nuget.org/packages/Serilog.Settings.Configuration) | Serilog configuration from AppSettings.json | Apache-2.0 |
| [Serilog.Sinks.Console](https://www.nuget.org/packages/Serilog.Sinks.Console) | Console log sink | Apache-2.0 |
| [Serilog.Sinks.File](https://www.nuget.org/packages/Serilog.Sinks.File) | Rolling-file log sink | Apache-2.0 |

### Analyzers (build-time only, `PrivateAssets=all` — not shipped with the application)

| Package | License |
|---------|---------|
| [AsyncFixer](https://www.nuget.org/packages/AsyncFixer) | Apache-2.0 |
| [Meziantou.Analyzer](https://www.nuget.org/packages/Meziantou.Analyzer) | MIT |
| [Microsoft.CodeAnalysis.BannedApiAnalyzers](https://www.nuget.org/packages/Microsoft.CodeAnalysis.BannedApiAnalyzers) | MIT |
| [Roslynator.Analyzers](https://www.nuget.org/packages/Roslynator.Analyzers) | Apache-2.0 |
| [SonarAnalyzer.CSharp](https://www.nuget.org/packages/SonarAnalyzer.CSharp) | [SONAR Source-Available License v1.0 (SSALv1)](https://www.sonarsource.com/license/ssal/) (not OSI-approved) |

### Optional packages (added only by the option shown)

| Option | Package | Purpose | License |
|--------|---------|---------|---------|
| `--otel` | [OpenTelemetry.Extensions.Hosting](https://www.nuget.org/packages/OpenTelemetry.Extensions.Hosting) | OpenTelemetry generic-host integration | Apache-2.0 |
| `--otel` | [OpenTelemetry.Exporter.Console](https://www.nuget.org/packages/OpenTelemetry.Exporter.Console) | Console exporter for traces and metrics | Apache-2.0 |
| `--otel` | [OpenTelemetry.Exporter.OpenTelemetryProtocol](https://www.nuget.org/packages/OpenTelemetry.Exporter.OpenTelemetryProtocol) | OTLP exporter | Apache-2.0 |
| `--unit-tests`, `--integration-tests` | [Microsoft.NET.Test.Sdk](https://www.nuget.org/packages/Microsoft.NET.Test.Sdk) | Test host (test projects only) | MIT |
| `--unit-tests`, `--integration-tests` | [xunit](https://www.nuget.org/packages/xunit) | Test framework (test projects only) | Apache-2.0 |
| `--unit-tests`, `--integration-tests` | [xunit.runner.visualstudio](https://www.nuget.org/packages/xunit.runner.visualstudio) | Test runner (test projects only) | Apache-2.0 |
| `--benchmarks` | [BenchmarkDotNet](https://www.nuget.org/packages/BenchmarkDotNet) | Benchmarks (benchmark project only) | MIT |

## Wolfgang.Template.Console.Aot (`cwconsole-aot`)

| Package | Purpose | License |
|---------|---------|---------|
| [System.CommandLine](https://www.nuget.org/packages/System.CommandLine) | AOT-compatible command-line parsing | MIT |
| [Microsoft.Extensions.Hosting](https://www.nuget.org/packages/Microsoft.Extensions.Hosting) | Generic host, dependency injection, configuration | MIT |
| [Microsoft.Extensions.Configuration.Binder](https://www.nuget.org/packages/Microsoft.Extensions.Configuration.Binder) | Configuration binding (source-generated binder) | MIT |

### Analyzers (build-time only, `PrivateAssets=all` — not shipped with the application)

| Package | License |
|---------|---------|
| [Meziantou.Analyzer](https://www.nuget.org/packages/Meziantou.Analyzer) | MIT |
| [Microsoft.CodeAnalysis.BannedApiAnalyzers](https://www.nuget.org/packages/Microsoft.CodeAnalysis.BannedApiAnalyzers) | MIT |
| [SonarAnalyzer.CSharp](https://www.nuget.org/packages/SonarAnalyzer.CSharp) | [SONAR Source-Available License v1.0 (SSALv1)](https://www.sonarsource.com/license/ssal/) (not OSI-approved) |

## Wolfgang.Template.Console.Subcommand (`cwsubcmd`)

Adds a class that uses the packages already referenced by the host application (McMaster.Extensions.CommandLineUtils, Microsoft.Extensions.Logging); it introduces no additional package references.

## Wolfgang.Template.Console.ETL-SubCommand (`cwsubcmdetl`)

| Package | Purpose | License |
|---------|---------|---------|
| [Wolfgang.Etl.Abstractions](https://www.nuget.org/packages/Wolfgang.Etl.Abstractions) | ETL extract/transform/load abstractions | MIT |
| [Polly.Core](https://www.nuget.org/packages/Polly.Core) | Retry, circuit breaker and timeout pipeline (only with `--resilience`) | BSD-3-Clause |

Plus the host application's existing packages, as with `cwsubcmd`.
