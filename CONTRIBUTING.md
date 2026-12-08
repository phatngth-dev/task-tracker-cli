# Contributing

## Branch model

| Branch | Purpose |
| ------ | ------- |
| `main` | Production-ready code. Every commit is releasable. |
| `develop` | Integration branch for the next release. |
| `release/<version>` | Release stabilisation, for example `release/0.1.0`. |
| `hotfix/<version>` | Urgent fixes cut from `main`, for example `hotfix/0.1.1`. |
| `feature/<topic>` | New features, cut from `develop`. |
| `bugfix/<topic>` | Non-urgent fixes, cut from `develop`. |
| `chore/<topic>` | Tooling, dependency and configuration changes. |
| `admin` | Repository automation, workflows, branch settings and secrets docs. |

Create working branches from `develop` (or `main` for hotfixes):

```bash
git switch develop
git pull
git switch -c feature/storage-report
```

Open a pull request back into `develop`. Merge `develop` into `main` only when
the integration branch is stable, or via a `release/<version>` branch.

## Local checks

```bash
dotnet restore task-tracker-cli.slnx
dotnet format task-tracker-cli.slnx --verify-no-changes
dotnet build task-tracker-cli.slnx -c Release
dotnet test task-tracker-cli.slnx -c Release
dotnet pack src/TaskTracker.Cli/TaskTracker.Cli.csproj -c Release -o artifacts/packages
```

CI runs the same format, build and test steps on Linux, Windows and macOS. The
package job also installs the packed tool and runs `task-cli --version` and
`task-cli help`.

## Release flow

1. Merge the release work into `main`.
2. Tag the release with a semantic version:

   ```bash
   git switch main
   git pull
   git tag v0.1.0
   git push origin v0.1.0
   ```

3. The `Release` workflow:
   - builds and tests the solution;
   - publishes self-contained single-file binaries for `linux-x64`,
     `linux-arm64`, `osx-x64`, `osx-arm64`, `win-x64` and `win-arm64`;
   - creates a GitHub release with generated notes, archives and
     `SHA256SUMS`.
4. The `Package` workflow packs the CLI as a .NET tool, pushes it to GitHub
   Packages, then uses NuGet.org trusted publishing (OIDC) to push it to
   NuGet.org. The `release` environment and the `package.yml` workflow must
   match the trusted publishing policy created on nuget.org.

Release and package workflows can also be started manually from the Actions tab.
Both accept a version without the `v` prefix.

## Packages

The CLI is published as the `TaskTracker.Cli` .NET tool. Consumers install it
with:

```bash
dotnet tool install --global TaskTracker.Cli
task-cli --version
```

To install from GitHub Packages:

```bash
dotnet nuget add source \
  https://nuget.pkg.github.com/phatngth-dev/index.json \
  --name github \
  --username <github-user> \
  --password <personal-access-token>

dotnet tool install --global TaskTracker.Cli --add-source github
```

## Repository settings

Keep `main` and `develop` protected with required CI checks and no force
pushes. Use the `admin` branch or an administrator bypass only for repository
automation changes that cannot wait for the normal flow.
