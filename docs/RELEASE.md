# Release guide

## Current package

- Version: `0.1.0`
- Platform: Windows x64
- Deployment: self-contained .NET publish; no separate .NET runtime installation is required
- Target framework: `net11.0`
- Archive: `release\WarSimBettor-0.1.0-win-x64.zip`

## Rebuild the package

From the repository root in PowerShell, run:

```powershell
.\scripts\package-release.ps1
```

The script publishes the game, copies the README and release/third-party documentation, stages available dependency license texts, and creates the ZIP archive. It requires the .NET SDK, network access on first restore, and the NuGet packages referenced by the game project.

## Verification

```powershell
dotnet build src\WarSimBettor.Game\WarSimBettor.Game.csproj -c Release
dotnet test tests\WarSimBettor.Core.Tests\WarSimBettor.Core.Tests.csproj -c Release
```

Inspect the extracted ZIP and launch `WarSimBettor.Game.exe` on a clean Windows x64 machine before publishing it. This repository currently defines no project-wide content or source license; the project owner should settle that before making source-reuse rights claims.
