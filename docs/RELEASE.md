# Release guide

## Current package

- Version: `0.1.6`
- Platform: Windows x64
- Deployment: self-contained .NET publish; no separate .NET runtime installation is required
- Target framework: `net11.0`
- Archive: `release\WarSimBettor-0.1.6-win-x64.zip`

## Rebuild the package

From the repository root in PowerShell, run:

```powershell
.\scripts\package-release.ps1
```

The script publishes the game, copies the README, changelog, project license, and release/third-party documentation, stages available dependency license texts, and creates the ZIP archive. It requires the .NET SDK, network access on first restore, and the NuGet packages referenced by the game project.

The Windows executable embeds the WARSIM application icon; MonoGame uses the matching embedded bitmap for the titlebar and taskbar through SDL. Regenerate both icon assets on Windows with `.\scripts\generate-app-icon.ps1`.

## Verification

```powershell
dotnet build src\WarSimBettor.Game\WarSimBettor.Game.csproj -c Release
dotnet test tests\WarSimBettor.Core.Tests\WarSimBettor.Core.Tests.csproj -c Release
```

Inspect the extracted ZIP and launch `WarSimBettor.Game.exe` on a clean Windows x64 machine before publishing it. The project's original source and content use the MIT License; third-party packages retain their own licenses.
