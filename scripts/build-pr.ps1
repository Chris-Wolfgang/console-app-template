#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Runs the build, test, coverage and security-scan subset of pr.yaml locally.

.DESCRIPTION
    Covers part of the PR workflow so you can catch common failures before
    pushing. It does NOT pack the templates, run the template smoke matrix
    (generate + build + test a project) or the generated-output snapshot check:
    for those, see tests/snapshots/snapshot.sh and the smoke steps in pr.yaml.
    Runs in order:
      1. Restore and build (Release)
      2. Run all tests across all target frameworks
      3. Generate coverage report and enforce threshold
      4. Run DevSkim security scan
      5. Run gitleaks secrets scan

.PARAMETER SkipTests
    Skip test execution (build only).

.PARAMETER SkipCoverage
    Skip coverage report generation and threshold enforcement.

.PARAMETER SkipSecurity
    Skip DevSkim and gitleaks scans.

.PARAMETER CoverageThreshold
    Minimum line coverage percentage required. Defaults to 95, the fleet policy
    for production assemblies. Mirrors CODECOV_MINIMUM in pr.yaml. No test
    project exists in this repo today, so Step 2 finds nothing under ./tests
    and Step 3 is skipped; the default applies as soon as one is added.

.EXAMPLE
    pwsh ./scripts/build-pr.ps1
    pwsh ./scripts/build-pr.ps1 -SkipSecurity
    pwsh ./scripts/build-pr.ps1 -CoverageThreshold 80
#>
param(
    [switch]$SkipTests,
    [switch]$SkipCoverage,
    [switch]$SkipSecurity,
    [int]$CoverageThreshold = 95
)

$ErrorActionPreference = 'Stop'
$failed = @()

function Write-Step($message) {
    Write-Host ""
    Write-Host "==========================================" -ForegroundColor Cyan
    Write-Host $message -ForegroundColor Cyan
    Write-Host "==========================================" -ForegroundColor Cyan
}

function Write-Pass($message) {
    Write-Host $message -ForegroundColor Green
}

function Write-Fail($message) {
    Write-Host $message -ForegroundColor Red
}


# Restores the tools pinned in .config/dotnet-tools.json once per run. Local tools
# resolve through the repo's manifest, so nothing needs ~/.dotnet/tools on PATH.
$script:localToolsRestored = $false
function Restore-LocalTools {
    if ($script:localToolsRestored) { return $true }
    dotnet tool restore | Out-Host
    if ($LASTEXITCODE -ne 0) {
        Write-Fail "dotnet tool restore failed (see .config/dotnet-tools.json)"
        return $false
    }
    $script:localToolsRestored = $true
    return $true
}

# ============================================================================
# STEP 1: Restore and Build
# ============================================================================
Write-Step "Step 1: Restore and Build (Release)"

# Mirror pr.yaml's "Restore and build all projects (Release)": restore and build every
# *.csproj under src/, one at a time. src/ConsoleAppTemplate.sln does not list the
# cwconsole companion projects (Content/tests/*, Content/benchmarks/*), so building the
# solution would miss a break that CI catches.
$projects = @(Get-ChildItem -Path 'src' -Recurse -Filter '*.csproj')
if ($projects.Count -eq 0) {
    Write-Fail "No projects found in src/"
    $failed += "Build"
}
else {
    $buildFailed = $false
    foreach ($proj in $projects) {
        dotnet restore $proj.FullName
        if ($LASTEXITCODE -ne 0) {
            Write-Fail "Restore failed for $($proj.Name)"
            $failed += "Restore"
            $buildFailed = $true
            break
        }
        dotnet build $proj.FullName --no-restore --configuration Release
        if ($LASTEXITCODE -ne 0) {
            Write-Fail "Build failed for $($proj.Name)"
            $failed += "Build"
            $buildFailed = $true
            break
        }
    }
    if (-not $buildFailed) {
        Write-Pass "Build succeeded ($($projects.Count) projects)"
    }
}

# ============================================================================
# STEP 2: Run Tests
# ============================================================================
if (-not $SkipTests -and $failed.Count -eq 0) {
    Write-Step "Step 2: Run Tests (all target frameworks)"

    # Mirrors pr.yaml's Stage 2 TFM parity check (guard 3). Findings are
    # warnings (exit 0); a non-zero exit means the evaluation itself broke and
    # is a failure here exactly as it is in CI.
    if (Test-Path './scripts/tfm-parity.ps1') {
        & pwsh -NoProfile -File './scripts/tfm-parity.ps1'
        if ($LASTEXITCODE -ne 0) {
            Write-Fail "TFM parity guard failed to run (exit $LASTEXITCODE)"
            $failed += "TFM parity"
        }
    }

    $testProjects = @(Get-ChildItem -Path './tests' -Recurse -File -Include '*.csproj', '*.vbproj', '*.fsproj' -ErrorAction SilentlyContinue)

    if ($testProjects.Count -eq 0) {
        Write-Host "No test projects found in ./tests — skipping"
    }
    else {
        foreach ($testProj in $testProjects) {
            Write-Host ""
            Write-Host "Testing: $($testProj.FullName)" -ForegroundColor White

            $content = Get-Content $testProj.FullName -Raw
            $tfmMatch = [regex]::Match($content, '<TargetFramework[s]?>([^<]+)</TargetFramework[s]?>')

            if (-not $tfmMatch.Success) {
                Write-Host "  No target frameworks found — skipping" -ForegroundColor Yellow
                continue
            }

            $frameworks = $tfmMatch.Groups[1].Value -split ';' |
                ForEach-Object { $_.Trim() } |
                Where-Object { $_ -match '^net(5\.0|6\.0|7\.0|8\.0|9\.0|10\.0|462|47|471|472|48|481|coreapp3\.1)$' }

            if ($frameworks.Count -eq 0) {
                Write-Host "  No compatible frameworks — skipping" -ForegroundColor Yellow
                continue
            }

            Write-Host "  Frameworks: $($frameworks -join ', ')"

            foreach ($fw in $frameworks) {
                Write-Host "  Testing: $fw" -ForegroundColor Yellow

                $testArgs = @(
                    $testProj.FullName,
                    '--configuration', 'Release',
                    '--framework', $fw,
                    '--logger', 'console;verbosity=normal'
                )

                if ($fw -match '^net([5-9]|[1-9][0-9]+)\.') {
                    $testArgs += '--collect:XPlat Code Coverage'
                    $testArgs += '--results-directory'
                    $testArgs += './TestResults'
                    if (Test-Path 'coverlet.runsettings') {
                        $testArgs += '--settings'
                        $testArgs += 'coverlet.runsettings'
                    }
                }

                dotnet test @testArgs

                if ($LASTEXITCODE -ne 0) {
                    Write-Fail "  Tests failed for $fw"
                    $failed += "Tests ($fw)"
                    break
                }
            }

            if ($failed.Count -gt 0) { break }
        }

        if ($failed.Count -eq 0) {
            Write-Pass "All tests passed"
        }
    }
}

# ============================================================================
# STEP 3: Coverage Report and Threshold
# ============================================================================
if (-not $SkipTests -and -not $SkipCoverage -and $failed.Count -eq 0) {
    Write-Step "Step 3: Coverage Report (threshold: ${CoverageThreshold}%)"

    $coverageFiles = Get-ChildItem -Path TestResults -Recurse -Filter coverage.cobertura.xml -ErrorAction SilentlyContinue

    if (-not $coverageFiles) {
        Write-Host "No coverage files found — skipping"
    }
    else {
        # ReportGenerator is pinned in .config/dotnet-tools.json. Run it as a local
        # tool: no global install, no PATH dependency, so it works from any shell or
        # account that has `dotnet` on PATH.
        if (-not (Restore-LocalTools)) {
            $failed += "Coverage"
        }

        dotnet reportgenerator `
            -reports:"TestResults/**/coverage.cobertura.xml" `
            -targetdir:"CoverageReport" `
            -reporttypes:"Html;TextSummary;MarkdownSummaryGithub;CsvSummary"

        if (Test-Path "CoverageReport/Summary.txt") {
            Write-Host ""
            Get-Content "CoverageReport/Summary.txt"
            Write-Host ""

            $failedProjects = @()
            foreach ($line in (Get-Content "CoverageReport/Summary.txt")) {
                if ($line -match '^\s*(\S+)\s+(\d+(?:\.\d+)?)%\s*$' -and $line -notmatch '^\s*Summary') {
                    $module = $Matches[1]
                    $percent = [int][math]::Floor([double]$Matches[2])

                    if ($percent -lt $CoverageThreshold) {
                        Write-Fail "  $module — ${percent}% (below ${CoverageThreshold}%)"
                        $failedProjects += "$module (${percent}%)"
                    }
                    else {
                        Write-Pass "  $module — ${percent}%"
                    }
                }
            }

            if ($failedProjects.Count -gt 0) {
                Write-Fail "Coverage gate FAILED: $($failedProjects -join ', ')"
                $failed += "Coverage"
            }
            else {
                Write-Pass "Coverage gate passed"
            }
        }
        else {
            Write-Host "Coverage report not generated — skipping threshold check"
        }
    }
}

# ============================================================================
# STEP 4: DevSkim Security Scan
# ============================================================================
if (-not $SkipSecurity) {
    Write-Step "Step 4: DevSkim Security Scan"

    # Pinned in .config/dotnet-tools.json and run as a local tool. A global
    # `devskim` lookup used to fail silently when ~/.dotnet/tools was not on
    # PATH: analyze never ran, no results file was written, and the step reported
    # "No security issues found". Any failure to run is now a failure.
    $devskimRan = $false
    $devskimExit = $null
    if (Restore-LocalTools) {
        dotnet devskim analyze `
            --source-code . `
            --file-format text `
            -E `
            --output-file devskim-results.txt `
            --ignore-rule-ids DS176209,DS137138 `
            --ignore-globs "**/api/**,**/CoverageReport/**,**/TestResults/**"
        # Same flags and ignored rules as pr.yaml. -E makes the exit code the number of
        # findings, so a non-zero exit fails here exactly as it fails the DevSkim step in CI.
        $devskimExit = $LASTEXITCODE
        $devskimRan = ($devskimExit -eq 0)
    }

    if (-not $devskimRan) {
        if (Test-Path "devskim-results.txt") { Get-Content "devskim-results.txt" -Raw | Write-Host }
        if ($null -eq $devskimExit) {
            # Restore-LocalTools failed, so DevSkim never ran and there is no exit code.
            Write-Fail "DevSkim did not run: dotnet tool restore failed (see .config/dotnet-tools.json)"
        }
        else {
            Write-Fail "DevSkim did not complete successfully (exit code $devskimExit)"
        }
        $failed += "DevSkim"
        Remove-Item "devskim-results.txt" -ErrorAction SilentlyContinue
    }
    elseif (Test-Path "devskim-results.txt") {
        $results = Get-Content "devskim-results.txt" -Raw
        if ($results -and $results -match '(?i)(error|critical|high)') {
            Write-Host $results
            Write-Fail "DevSkim found security issues"
            $failed += "DevSkim"
        }
        else {
            Write-Pass "No critical security issues found"
        }
        Remove-Item "devskim-results.txt" -ErrorAction SilentlyContinue
    }
    else {
        Write-Pass "No security issues found"
    }
}

# ============================================================================
# STEP 5: Gitleaks Secrets Scan
# ============================================================================
if (-not $SkipSecurity) {
    Write-Step "Step 5: Gitleaks Secrets Scan"

    $gitleaks = Get-Command gitleaks -ErrorAction SilentlyContinue
    if (-not $gitleaks) {
        Write-Host "gitleaks not found — installing..."
        $version = "8.24.0"
        # SHA-256 of each archive, from the release's gitleaks_<version>_checksums.txt. Update
        # them together with $version (and the linux_x64 copy in .github/workflows/pr.yaml).
        $sha256 = @{
            "gitleaks_8.24.0_windows_x64.zip"    = "dab91070b01feec49bd157375085c93a16fe85e13b3bff6916aaaa0a3b3b5fac" # DevSkim: ignore DS173237 (a checksum, not a secret)
            "gitleaks_8.24.0_linux_x64.tar.gz"   = "cb49b7de5ee986510fe8666ca0273a6cc15eb82571f2f14832c9e8920751f3a4" # DevSkim: ignore DS173237 (a checksum, not a secret)
            "gitleaks_8.24.0_darwin_x64.tar.gz"  = "bd9ed3294c086f10dcc5fc25de57d44ba940c19c1a5a3d5f1cfeb10b9dff005e" # DevSkim: ignore DS173237 (a checksum, not a secret)
            "gitleaks_8.24.0_darwin_arm64.tar.gz" = "a3d281867df087ded8c2f9afd35d61ff923a25e64caa127b720991ee433d763b" # DevSkim: ignore DS173237 (a checksum, not a secret)
        }
        # Downloads $archive to $path and stops unless its SHA-256 matches the pinned value.
        function Get-VerifiedGitleaksArchive([string] $archive, [string] $path) {
            $url = "https://github.com/gitleaks/gitleaks/releases/download/v${version}/$archive"
            Invoke-WebRequest -Uri $url -OutFile $path -UseBasicParsing
            $actual = (Get-FileHash -Path $path -Algorithm SHA256).Hash.ToLowerInvariant()
            if ($actual -ne $sha256[$archive]) {
                Remove-Item $path -ErrorAction SilentlyContinue
                throw "gitleaks archive $archive failed its SHA-256 check (expected $($sha256[$archive]), got $actual)"
            }
        }
        if ($IsWindows -or $env:OS -match 'Windows') {
            $archive = "gitleaks_${version}_windows_x64.zip"
            $dest = Join-Path $env:LOCALAPPDATA "gitleaks"
            New-Item -ItemType Directory -Force -Path $dest | Out-Null
            $zip = Join-Path $env:TEMP $archive
            Get-VerifiedGitleaksArchive $archive $zip
            Expand-Archive -Path $zip -DestinationPath $dest -Force
            Remove-Item $zip -ErrorAction SilentlyContinue
            $env:PATH = "$dest;$env:PATH"
        }
        else {
            # gitleaks ships separate darwin / linux builds, and on macOS we
            # also have to pick between x64 (Intel) and arm64 (Apple Silicon).
            # Without this branch the macOS path would download the Linux
            # tarball and either fail to install or install an incompatible
            # binary.
            if ($IsMacOS) {
                $arch = if ([System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture -eq 'Arm64') { 'arm64' } else { 'x64' }
                $archive = "gitleaks_${version}_darwin_${arch}.tar.gz"
            }
            else {
                $archive = "gitleaks_${version}_linux_x64.tar.gz"
            }
            # Install to a user-writable location instead of /usr/local/bin
            # (which would require sudo for most local dev shells). $HOME/.local/bin
            # is on PATH by default on most Linux distros and macOS; if not, prepend it.
            $localBin = Join-Path $HOME ".local/bin"
            New-Item -ItemType Directory -Force -Path $localBin | Out-Null
            $tarball = Join-Path ([IO.Path]::GetTempPath()) $archive
            Get-VerifiedGitleaksArchive $archive $tarball
            tar xzf $tarball -C $localBin gitleaks
            Remove-Item $tarball -ErrorAction SilentlyContinue
            if (-not ($env:PATH -split [IO.Path]::PathSeparator | Where-Object { $_ -eq $localBin })) {
                $env:PATH = "$localBin$([IO.Path]::PathSeparator)$env:PATH"
            }
        }
    }

    gitleaks detect --source . --verbose --redact
    if ($LASTEXITCODE -ne 0) {
        Write-Fail "Gitleaks found secrets"
        $failed += "Gitleaks"
    }
    else {
        Write-Pass "No secrets detected"
    }
}

# ============================================================================
# Summary
# ============================================================================
Write-Host ""
Write-Host "==========================================" -ForegroundColor Cyan
Write-Host "SUMMARY" -ForegroundColor Cyan
Write-Host "==========================================" -ForegroundColor Cyan

if ($failed.Count -gt 0) {
    Write-Fail "FAILED: $($failed -join ', ')"
    exit 1
}
else {
    Write-Pass "All checks passed"
    exit 0
}
