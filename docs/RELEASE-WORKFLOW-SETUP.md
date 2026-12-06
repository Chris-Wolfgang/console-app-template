# Release Workflow Setup Guide

This guide explains how to configure a repository to use the standard `release.yaml` workflow. The same checklist applies whether you are bootstrapping a new repo from `repo-template` or auditing an existing one.

## Overview

The release workflow triggers when you **publish a GitHub Release** and implements a comprehensive validation and automatic deployment process that:
- ✅ Validates the release build (`Validate Release Build` job)
- ✅ Packs and validates the NuGet package (`Pack & Validate NuGet` job)
- ✅ Automatically publishes to NuGet.org after validation passes (`Publish to NuGet.org`)
- ✅ Builds and deploys versioned documentation to GitHub Pages
- ✅ Attaches release artifacts to the GitHub Release

> **Note**: this repo is a `dotnet new` template host with no test suite. The workflow's test and coverage-gate steps detect that no `*Test*.csproj` exists under `tests/` and skip themselves with a notice rather than failing the release. In a library repo those same steps are hard requirements — if you copy this guide there, update this overview to reflect that repo's `release.yaml` jobs.

## Required Configuration

Complete the following one-time setup so that the workflow can publish releases:

### Configure Trusted Publishing (OIDC)

Publishing uses **NuGet Trusted Publishing** — no long-lived `NUGET_API_KEY` secret.
The workflow presents a GitHub OIDC token and `NuGet/login` exchanges it for a
short-lived (~1 hour) key at push time.

**One-time setup on nuget.org** (Account → Trusted Publishing), one policy **per
package id** (`Wolfgang.Template.Console`, `Wolfgang.Template.Console.Aot`,
`Wolfgang.Template.Console.Subcommand`, `Wolfgang.Template.Console.ETL-SubCommand`):

1. **Repository owner:** `Chris-Wolfgang`
2. **Repository:** `console-app-template`
3. **Workflow file:** `release.yaml`
4. (Optional) restrict to the environment/branch you release from.

**What this does:** the `publish-nuget` job (with `permissions: id-token: write`)
mints an OIDC token; `NuGet/login` trades it for a temporary key scoped to these
packages from this repo. Nothing long-lived is stored, so there is no key to leak
or rotate. (If you previously configured a `NUGET_API_KEY` secret, delete it.)

### Verify Branch Protection Rules

**Location:** Settings → Branches → main (or Settings → Rules → Rulesets)

> **Note:** Repos created from `repo-template` ship with `scripts/Setup-BranchRuleset.ps1`, which configures branch protection interactively (option `[1]` for single-developer mode, `[2]` for multi-developer mode). The script may not be present in older repos — if it is missing, configure the equivalent settings manually using the checklist below.

Ensure the following settings are enabled:

- ✅ **Require a pull request before merging**
  - **Single developer repos:** 0 approvals (default)
  - **Multi-developer repos:** 1+ approvals (recommended)
- ✅ **Require status checks to pass before merging**
  - Required checks should include this repo's `pr.yaml` job names:
    - "Secrets Scan (gitleaks)"
    - "Detect .NET Projects"
    - "Build & Validate Templates"
    - "Template Smoke (<os>, SDK <version>)" — one per matrix cell
    - "Changelog Fragment Check"
    - "ReSharper InspectCode"
    - "Security Scan (DevSkim)"
  - (There is no CodeQL workflow in this repo. Library repos use their Stage 1/2/3 test-matrix job names instead.)
- ✅ **Require branches to be up to date before merging**
- ✅ **Require conversation resolution before merging**
- ✅ **Do not allow bypassing the above settings** (recommended, even for admins)
- ✅ **Restrict deletions**
- ✅ **Require linear history** (optional but recommended)

**What this does:** Ensures all code merged to `main` has passed comprehensive validation, preventing broken releases.

## Testing the Release Workflow

After completing the setup, test the workflow by creating a GitHub Release:

1. Go to your repository's **Releases** page
2. Click **"Draft a new release"**
3. Choose or create a tag (e.g., `v0.0.1-test`)
4. Add a title and description (optional for a test)
5. Check **"Set as a pre-release"** for test releases
6. Click **"Publish release"**

The workflow triggers automatically when the release is published.

### Expected Workflow Behavior

1. **Job 1: validate-release** (2-5 minutes)
   - Checks the release tag matches the `.csproj` version
   - Restores and builds the solution in Release
   - The test and coverage steps find no `*Test*.csproj` under `tests/` and skip with a notice
   - ✅ Auto-passes if the build succeeds

2. **Job 2: pack-and-validate** (2-5 minutes)
   - Packs NuGet packages
   - Performs smoke test installation
   - Generates the SBOM (CycloneDX), writes `SHA256SUMS.txt` and `BUILD-MANIFEST.txt`,
     and attests build provenance for the packages
   - Uploads packages and the provenance bundle as artifacts
   - ✅ Auto-passes if packages are valid

   **verify-docs-build** runs after it and skips with a notice here (no `docfx_project/docfx.json`).

3. **Job 3: publish-nuget** (1-2 minutes)
   - Logs in via OIDC trusted publishing (`NuGet/login` → temporary key)
   - Publishes packages to NuGet.org automatically
   - ✅ Auto-completes if the trusted-publishing policy matches this repo/workflow

4. **Job 4: update-release-artifacts** (under a minute)
   - Attaches the packages, SBOM, `SHA256SUMS.txt`, `BUILD-MANIFEST.txt` and the provenance
     bundle to the GitHub Release (the only job with `contents: write`)

`trigger-docs` runs only when a DocFX project exists, so it is skipped here.

### Monitoring the Workflow

- **Actions Tab:** Shows workflow progress in real-time
- **Artifacts:** Each job uploads artifacts (coverage reports, packages)
- **Releases:** Check the Releases page after successful completion

## Troubleshooting

### Trusted-publishing login fails (401 / no matching policy)

**Problem:** The `publish-nuget` job fails at `NuGet/login` or `dotnet nuget push`
with an unauthorized / no-matching-trusted-publishing-policy error.

**Solution:**
1. Confirm a Trusted Publishing policy exists on nuget.org for **each** package id,
   with owner `Chris-Wolfgang`, repo `console-app-template`, workflow `release.yaml`.
2. Confirm the `publish-nuget` job has `permissions: id-token: write`.
3. Re-run the workflow from the Actions tab (do not re-publish the release).

### Smoke Test Fails to Install Package

**Problem:** Package packs successfully but fails smoke test installation.

**Solution:**
1. Check package dependencies in `.csproj`
2. Verify framework compatibility in `<TargetFrameworks>`
3. Test locally: `dotnet pack` then try installing in a test project
4. Fix packaging issues and re-publish the release (or re-run the workflow from the Actions tab)

## Production Release Checklist

Before creating a production GitHub Release (e.g., `v1.0.0`):

- [ ] The smoke matrix and snapshot check pass (pr.yaml / snapshot.yml workflows)
- [ ] Security scan shows no critical issues
- [ ] Version numbers updated in all four template-pack `.csproj` files
- [ ] `CHANGELOG.md` assembled from the fragments (`pwsh ./scripts/changelog.ps1 assemble`)
- [ ] All PRs merged to `main` branch
- [ ] Local build succeeds: `dotnet build src/ConsoleAppTemplate.sln --configuration Release`
- [ ] Local snapshot check passes: `bash tests/snapshots/snapshot.sh`

**Create a production release:**
1. Go to your repository's **Releases** page
2. Click **"Draft a new release"**
3. Choose or create the version tag (e.g., `v1.0.0`) targeting `main`
4. Add a title and release notes
5. Click **"Publish release"**

**After workflow completes:**
- [ ] Verify packages appear on NuGet.org
- [ ] Test installing package from NuGet.org in a clean project
- [ ] Announce release (if applicable)

## Workflow Architecture

```
┌─────────────────────────────────────────────────────────────┐
│  Trigger: Published GitHub Release                          │
└─────────────────────────────────────────────────────────────┘
                            │
                            ▼
┌─────────────────────────────────────────────────────────────┐
│  Job 1: validate-release (Windows)                          │
│  • Verify release tag matches csproj version                │
│  • Restore & Build                                          │
│  • Test + coverage steps skip (no test projects)            │
└─────────────────────────────────────────────────────────────┘
                            │
                            ▼ (only if the build passes)
┌─────────────────────────────────────────────────────────────┐
│  Job 2: pack-and-validate (Windows)                         │
│  • Restore & Build (fresh)                                  │
│  • Pack NuGet packages                                      │
│  • Smoke test installation                                  │
│  • Upload package artifacts                                 │
└─────────────────────────────────────────────────────────────┘
                            │
                            ▼ (only if packing succeeds)
┌─────────────────────────────────────────────────────────────┐
│  Job 3: publish-nuget (Windows)                             │
│  • Download packages                                        │
│  • NuGet/login (OIDC → temporary key)                       │
│  • Publish to NuGet.org automatically                       │
└─────────────────────────────────────────────────────────────┘
                            │
                            ▼
┌─────────────────────────────────────────────────────────────┐
│  Job 4: update-release-artifacts (Ubuntu)                   │
│  • Attach packages, SBOM, SHA256SUMS.txt,                   │
│    BUILD-MANIFEST.txt and provenance to the Release         │
└─────────────────────────────────────────────────────────────┘
```

Job 2 also generates the SBOM, `SHA256SUMS.txt`, `BUILD-MANIFEST.txt` and the build
provenance attestation. `verify-docs-build` (between jobs 2 and 3) and `trigger-docs`
skip here because there is no DocFX project.

## Key Improvements Over Previous Workflow

| Issue | Before | After |
|-------|--------|-------|
| **Framework Coverage** | Default framework only | Not applicable here: no test projects (the release.yaml test and coverage steps skip) |
| **Code Coverage** | Not enforced | Not applicable here: no test projects |
| **Package Validation** | None | Smoke test installation |
| **Deployment** | Incomplete publish script | Automatic publishing after validation |
| **Secret Validation** | None | No publishing secret: OIDC trusted publishing (`NuGet/login`) |
| **GitHub Releases** | Not used as trigger | Workflow triggered by published release |
| **Build Efficiency** | Duplicate builds in each job | Build once per job with dependencies |
| **Test Logging** | No logger parameter | Console logging with verbosity |
| **Permissions** | Read-only | `contents: read` by default; only `update-release-artifacts` (and `trigger-docs`, when a DocFX project exists) get `contents: write` |

## Support

If you encounter issues not covered in this guide:

1. Check the Actions tab of this repository on GitHub for detailed logs
2. Review artifacts uploaded by failed jobs
3. Consult the [GitHub Actions documentation](https://docs.github.com/en/actions)
4. Open an issue in this repository with:
   - Workflow run URL
   - Error message and logs
   - Steps to reproduce
