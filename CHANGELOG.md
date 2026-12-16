# Changelog

Notable changes for War Sim Bettor are recorded here.

## Unreleased

## 0.1.8 - 2026-12-16

### Balanced

- Mirror both base layouts and combat approach lanes so defending structures and attack routes are positioned symmetrically for Allied and Pact.

## 0.1.7 - 2026-12-16

### Balanced

- Reduce base garrisons from 6% to 2% of ground forces, cap them at four units, and prefer infantry over heavier units.

## 0.1.6 - 2026-12-16

### Fixed

- Generate the next battle and reset scouting intel when continuing from the battle-results popup, preventing the ended battle from restarting.

## 0.1.5 - 2026-12-15

### Added

- Show a click-through battle-results popup with the winner, wager outcome, payout, net result, and bankroll before returning to the main menu.

## 0.1.4 - 2026-12-15

### Added

- Add an in-battle speed slider from 100% to 500%, positioned below the narrower battle analytics panel.

## 0.1.3 - 2026-12-15

### Added

- Add an original six-size WARSIM app icon to the Windows executable, titlebar, and taskbar.

## 0.1.2 - 2026-12-15

### Added

- Add a confirmation-protected New Game option to reset player and country progression.
- Show command-center health when zoomed in near a base.
- Keep a small ground-unit garrison at each main base.

## 0.1.1 - 2026-12-15

### Fixed

- Keep units advancing toward the actual enemy command center while engaging nearby enemies.
- End battles immediately when a command center is destroyed, or when a faction loses all combat units; show the winner and wager payout.
- Add a large explosion effect and sound when a command center is destroyed.
- Make the window resizable while scaling the 1920x1080 game canvas and mouse input consistently.

## 0.1.0 - 2026-12-15

Initial packaged Windows release.

### Added

- Real-time battles with procedurally generated, destructible maps, country rosters, unit groups, and opposing command centers.
- Pre-battle and live wagers, dynamic odds, battle analytics, tactical interventions, and persistent player/country progression.
- Officers' Mess games: Blackjack, Roulette, and Prize Wheel; plus War Room upgrades and cosmetics.
- Camera pan/zoom, minimap navigation, key-layout help, and a resizable window with a 1920x1080 virtual canvas.
- An original layered procedural score with sustained horns, a trumpet lead, and low drum accents that grow with battle intensity.
- Faction-themed battlefield colors, country flags on command centers, and generated impact sounds.
- Self-contained Windows x64 packaging, project documentation, author credits, and third-party notices.

### Release notes

- The packaged game targets Windows x64 and includes the .NET runtime.
- The source projects target `net11.0`, while the original design specification names .NET 8.
- Original project source and content are licensed under MIT; third-party dependencies retain their own licenses.
- The core test suite contains 15 passing tests.
