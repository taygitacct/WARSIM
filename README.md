# War Sim Bettor

War Sim Bettor is a Windows game about analyzing fictionalized country matchups, placing wagers, and watching large AI-driven battles unfold across destructible procedural maps. Between battles, players can visit the Officers' Mess casino and the War Room.

## Battle objectives

Units advance toward the opposing command center while fighting nearby threats. Destroying a command center ends the battle immediately. A faction is also defeated if it loses all combat units; its command center is destroyed and the surviving faction wins. Victory updates the country record and settles any wagers.

Each base keeps a small garrison of ground defenders. Zoom in and center the camera near a command center to see its current health readout. The pre-battle **New Game** option resets credits, debt, country records, unlocks, and match history after confirmation.

## Play

The packaged Windows x64 release is self-contained. Extract the release ZIP and run `WarSimBettor.Game.exe`. No separate .NET installation is needed for that package.

The game window is resizable. The 1920x1080 layout scales proportionally to fit, with letterboxing when the window's aspect ratio differs.

The pre-battle screen includes a music slider. Its midpoint (50%) is the original base mix; 0% is silent and 100% is twice the base level. The setting is adjusted by clicking or dragging the slider.

## Controls

- **Pre-battle:** Left/Right selects a side; Up/Down changes the wager; Enter places the wager; I scouts; C opens the Officers' Mess.
- **Battle camera:** WASD or arrow keys pan; hold left or middle mouse and drag to pan; mouse wheel zooms.
- **Battle support:** Q backs Allied, E backs Pact, and number keys activate available interventions.
- **Live wager windows:** click an available wager choice.

The in-game **Key Layout** button shows the complete current keyboard layout.

## Build and test from source

Requirements: Windows x64 and the .NET 11 SDK. The projects currently target `net11.0`; this intentionally differs from the original design document's .NET 8 target.

```powershell
dotnet run --project src\WarSimBettor.Game\WarSimBettor.Game.csproj
dotnet test tests\WarSimBettor.Core.Tests\WarSimBettor.Core.Tests.csproj
```

Create a self-contained Windows x64 package:

```powershell
.\scripts\package-release.ps1
```

The package is written to `release\WarSimBettor-0.1.1-win-x64.zip`. Build outputs and release archives are excluded from source-control tracking by `.gitignore`.

## Save data

Player progression is stored at `%APPDATA%\WarSimBettor\save_data.json`.

## Changelog

See [CHANGELOG.md](CHANGELOG.md) for the initial release contents and later changes.

## Authorship and music

Implementation changes, the original procedural soundtrack, and the release documentation in this project were authored by an AI assistant using Copilot SDK in VS Code, at the project owner's direction. The project concept and requirements were supplied by the project owner.

The soundtrack is generated from original procedural synthesis, with layered brass-like tones and percussion. It does not reproduce or transcribe music from the films or compositions used as broad mood references.

## Third-party software and project license

The game uses MonoGame DesktopGL and its runtime dependencies. See [Third-party notices](docs/THIRD_PARTY_NOTICES.md) for package versions and license references.

The project's original source and content are licensed under the MIT License; see [LICENSE](LICENSE). Third-party software remains under its respective license and is not relicensed by this project.
