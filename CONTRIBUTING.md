# Contributing to console-app-template

Thank you for your interest in contributing to **console-app-template**! We welcome contributions to help improve this project.

## How Can You Contribute?

You can contribute in several ways:
- Reporting bugs
- Suggesting enhancements
- Submitting pull requests for new features or bug fixes
- Improving documentation
- Writing or improving tests

**Please note:** Before coding anything please check with me first by entering an issue and getting approval for it. PRs are more likely to get merged if I have agreed to the changes.

---

## Getting Started

1. **Fork the repository** and clone it locally.
2. **Enable the pre-commit secret scan** (once per clone). The repository ships a
   [gitleaks](https://github.com/gitleaks/gitleaks) hook in `.githooks/pre-commit` that blocks
   commits containing credentials; CI runs the same scan, so enabling it locally only saves you a
   failed PR check:
   ```sh
   git config core.hooksPath .githooks
   ```
   Install the `gitleaks` CLI (`winget install gitleaks` / `brew install gitleaks`). Without it the
   hook prints a warning and lets the commit through. `git commit --no-verify` skips it for one commit.
3. **Create a new branch** for your feature or bug fix:
   ```sh
   git checkout -b your-feature-name
   ```
4. **Make your changes** and commit them with clear messages:
   ```sh
   git commit -m "Describe your changes"
   ```
5. **Push your branch** to your fork:
   ```sh
   git push origin your-feature-name
   ```
6. **Open a pull request** describing your changes.

7. **PR Checks:**  
   Once you create a pull request (PR), several Continuous Integration (CI) steps will run automatically. These may include:
   - Building and packing the template packs
   - Generating a project from each template and building it (the smoke matrix and the snapshot check)
   - Checking code style and linting
   - Running static analysis with multiple static analyzers (see list below)
   - Checking for a changelog fragment: a PR that changes `src/` must add a file under
     `changelog/unreleased/` (see `changelog/unreleased/README.md`) or carry the
     `no-changelog` label

   **It is important to make sure that all CI steps pass before your PR can be merged.**
   - If any CI step fails, please review the error messages and update your PR as needed.
   - Maintainers will review your PR once all checks have passed.

---

## Code Quality Standards

This project maintains **extremely high code quality standards** through multiple layers of static analysis and automated enforcement.

### The 6 Analyzers

The console template content project (`src/ConsoleAppTemplate/Content/ConsoleAppTemplate.csproj` — the same `.csproj` a generated `cwconsole` app gets) is analyzed by these tools during build:

1. **Microsoft.CodeAnalysis.NetAnalyzers** (Built-in .NET SDK)
   - Correctness, performance, and security rules
   - Latest analysis level enabled

2. **Roslynator.Analyzers**
   - 500+ refactoring and code quality rules
   - Advanced C# pattern detection

3. **AsyncFixer**
   - Detects async/await anti-patterns
   - Ensures proper `ConfigureAwait()` usage
   - Prevents fire-and-forget async calls

4. **Meziantou.Analyzer**
   - Comprehensive code quality checks
   - Performance optimizations
   - Best practice enforcement

5. **SonarAnalyzer.CSharp**
   - Industry-standard code analysis
   - Security vulnerability detection
   - Code smell identification

6. **Microsoft.CodeAnalysis.BannedApiAnalyzers**
   - Enforces the async-first rules in `BannedSymbols.txt` (RS0030, see below)

The native-AOT content project (`src/AotConsoleTemplate/Content/AotConsoleTemplate.csproj`) references Meziantou, Sonar and the banned-API analyzer only; the template-pack `.csproj` files contain no code.

### Async-First Guidelines

Generated apps are async end to end, and contributions should keep them that way. Each content project ships a `BannedSymbols.txt` wired into `Microsoft.CodeAnalysis.BannedApiAnalyzers`, so calling a listed API is RS0030 - a warning in Debug and an error in Release builds of the generated app. The root `BannedSymbols.txt` is the fleet-synced reference copy; keep the two content copies in step with it. The following APIs are **banned**:

#### ❌ Blocking Async Operations
```csharp
// Banned - blocks threads
task.Wait();
task.Result;
Task.WaitAll(tasks);

// Required - truly async
await task;
await Task.WhenAll(tasks);
```

#### ❌ Synchronous I/O
```csharp
// Banned
File.ReadAllText(path);
stream.Read(buffer, 0, count);

// Required
await File.ReadAllTextAsync(path);
await stream.ReadAsync(buffer, 0, count);
```

#### ❌ Thread Blocking
```csharp
// Banned
Thread.Sleep(1000);
Console.ReadLine();

// Required
await Task.Delay(1000);
// Avoid blocking console reads in async code
```

#### ❌ Obsolete/Insecure APIs
```csharp
// Banned
var client = new WebClient();
var formatter = new BinaryFormatter();
var now = DateTime.Now; // Use DateTimeOffset

// Required
var client = new HttpClient();
// Use System.Text.Json.JsonSerializer
var now = DateTimeOffset.UtcNow;
```

**Why?** This ensures all code is **truly asynchronous** and **non-blocking**, providing optimal performance in async contexts.

---

## Build and Test Instructions

### Prerequisites
- .NET 10.0 SDK or later
- PowerShell Core (optional, for formatting scripts)

### Build the Project

This repo has no root `.sln`/`.csproj` — the solution lives at `src/ConsoleAppTemplate.sln`, so the `dotnet` commands below pass it explicitly. The same applies to the `Run Tests` and `Code Formatting` sections that follow.

```bash
# Restore NuGet packages
dotnet restore src/ConsoleAppTemplate.sln

# Build in Release configuration (enforces all analyzers)
dotnet build src/ConsoleAppTemplate.sln --configuration Release
```

**Note:** Release builds treat all analyzer warnings as errors (`<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`). Debug builds allow warnings to facilitate development.

Alternatively, run `pwsh ./scripts/build-pr.ps1` from the repo root — it wraps restore + build + DevSkim + gitleaks with the right paths baked in (its test and coverage steps skip themselves because there are no test projects).

### Run Tests

This repo has no `dotnet test` projects (it is a `dotnet new` template pack — `pr.yaml` documents "No unit-test stage"). The tests are:

- **Snapshot check** — `tests/snapshots/snapshot.sh` packs the console template, generates a project with the default options and with every option enabled, hashes every emitted file and compares against the goldens `tests/snapshots/cwconsole.manifest` and `cwconsole-all-options.manifest`. CI runs it in `snapshot.yml`. Any change under `src/ConsoleAppTemplate/Content/` changes the goldens — regenerate and commit them:

  ```bash
  bash tests/snapshots/snapshot.sh            # check mode (what CI runs)
  bash tests/snapshots/snapshot.sh --update   # regenerate the goldens after an intended change
  ```

- **Smoke matrix** — the `Template Smoke (...)` jobs in `pr.yaml` pack `cwconsole`, `cwsubcmd` and `cwsubcmdetl` (`cwconsole-aot` has its own `aot-smoke.yml`), install them into the runner's template hive, generate a project per option set and build it in Release (where warnings are errors); the all-options leg also runs the commands, `dotnet test` and the cli-contract scripts. To reproduce one cell locally: `dotnet pack` the template pack, `dotnet new install` the `.nupkg`, `dotnet new cwconsole -n SmokeApp -o SmokeApp`, `cd SmokeApp`, `dotnet build -c Release`.

### Code Formatting

This project uses `.editorconfig` for consistent code style:

```bash
# Format all code
dotnet format src/ConsoleAppTemplate.sln

# Check formatting without changes (CI does not run this; see docs/README-FORMATTING.md)
dotnet format src/ConsoleAppTemplate.sln --verify-no-changes

# PowerShell formatting script (resolves the solution path itself)
pwsh ./scripts/format.ps1
```

See [docs/README-FORMATTING.md](docs/README-FORMATTING.md) for detailed formatting rules.

---

## .editorconfig Rules

Key style rules enforced:

- **Indentation:** 4 spaces (C#), 2 spaces (XML/JSON)
- **Line endings:** LF (Unix-style)
- **Charset:** UTF-8
- **Trim trailing whitespace:** Yes
- **Final newline:** Yes
- **Braces:** New line style (Allman)
- **Naming:** PascalCase for public members, camelCase for parameters/locals
- **File-scoped namespaces:** Preferred (`csharp_style_namespace_declarations = file_scoped:suggestion`); all shipped template sources use them
- **`var` preferences:** Use for built-in types and when type is obvious
- **Null checks:** Prefer pattern matching (`is null`, `is not null`)

View the complete configuration in [.editorconfig](.editorconfig).

---

## Guidelines

- Follow the coding style used in the project.
- Write clear, concise commit messages.
- Add relevant tests for new features or bug fixes.
- Document any public APIs with XML documentation comments.
- Ensure all analyzer warnings are addressed (they're treated as errors in Release builds).
- Use async/await patterns - no blocking calls allowed.
- Include `CancellationToken` parameters in async methods where appropriate.

---

## Pull Requests

- Ensure your pull request passes all tests and analyzer checks.
- Respond to review feedback in a timely manner.
- Reference related issues in your pull request description.
- Keep changes focused and atomic - one feature/fix per PR.
- Update documentation if you change public APIs.

---

## Code of Conduct

Please be respectful and considerate in all interactions. See [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md) for our community guidelines.

---

Thank you for contributing! 🎉
