# War Sim Bettor — Game Design & AI Implementation Guide (C# / .NET 8 + MonoGame)

> **How to use this document in VS Code:** Feed this file as context (`@war_sim_bettor_spec.md`) to your AI coding assistant. This spec is locked to **C# (.NET 8) + MonoGame** and is designed as both a complete architectural blueprint and a creative springboard—use **Section 12** to let the AI add emergent polish, juicy chaos, and fun surprises while building through **Section 13 (Implementation Roadmap)**.

## 1. High-Level Concept

**War Sim Bettor** is a massive-scale, procedurally generated, real-time military simulation and wagering game rendered in a *Command & Conquer: Red Alert 2*-inspired 2.5D isometric/top-down aesthetic.

Instead of directly commanding an army, you act as a high-stakes **war profiteer and tactical speculator**. Before each battle, you analyze two opposing real-world-inspired nations—one from the **Allied Coalition ("Good Guys")** and one from the **Iron Pact ("Bad Guys")**—place an initial wager based on historical power ratings and win/loss records, and watch **hundreds of AI-driven units** clash across a **huge, 100% destructible, procedurally generated map**.

During combat, you have **minimal direct control**: you are offered **2–3 brief windows** to trigger **historically inspired tactical nudges** (costing Credits) and **2–3 live in-battle wagers** whose odds shift dynamically based on who is winning. Between battles, you can spend winnings on upgrades, intel, and cosmetics—or hit the **Officers' Mess Casino** (Blackjack, Roulette, Prize Wheel) to grow your bankroll.

## 2. Tech Stack & MonoGame Architecture

**Locked Stack:** **C# (.NET 8) + MonoGame (`MonoGame.Framework.DesktopGL`)**

| Layer / Library | Purpose | Notes for AI Scaffolding |
| :--- | :--- | :--- |
| **Runtime** | **.NET 8 (C# 12)** | Use `System.Text.Json` for save data, `record`/`struct` types for hot-path data, and clean nullable reference types. |
| **Rendering & Input** | **MonoGame (`DesktopGL`)** | 2.5D sprite-batched rendering, `Matrix` 2D camera transforms for smooth zoom/pan, custom HLSL/GLSL shaders (e.g., CRT filter, team-color palette swap). |
| **UI System** | **ImGui.NET** or **Myra** (MonoGame UI) | Recommended: `ImGui.NET` or a custom Red Alert 2-style metallic sidebar + modal overlay system for betting slips, live odds tickers, and casino mini-games. |
| **Audio** | **MonoGame `SoundEffect` / `Song`** | Procedural or layered SFX pooling (cap simultaneous explosion voices so 400 units don't clip audio). |

### Core Architectural Principle: Decoupled High-Scale Simulation
To smoothly simulate **300–1,000+ active units** and **thousands of destructible map tiles/props** at 60 FPS:
- **`SimulationCore` (Headless Fixed-Timestep @ 60 Hz):**
  - **Spatial Hash Grid / Uniform Grid:** Partition the large map into `16x16` or `32x32` tile buckets so unit target acquisition, collision avoidance, and AoE splash damage run in `O(1)` local lookups instead of `O(N²)`.
  - **Object Pooling:** Pool `Projectile`, `Particle`, `Decal`, and `FloatingText` structs to eliminate GC spikes during massive artillery barrages.
  - **Battalion / Battle Group AI:** Units spawn and maneuver in coordinated **Battle Groups** (Armored Spearhead, Infantry Wave, Artillery Battery, Air Wing) rather than wandering individually.
- **`EconomyAndBetting`:** Pre-battle odds engine, live momentum evaluator, prop bets, bankroll/loans, and casino side games.
- **`PersistenceLayer`:** Country power drift, win/loss ratios, match history, and player progression saved to `save_data.json`.
- **`PresentationLayer`:** 2.5D isometric/top-down `SpriteBatch` renderer with frustum culling (only draw tiles/units inside the current camera viewport), strategic zoom-out icons, and Red Alert 2-style HUD.

## 3. Core Gameplay Loop

1. **Matchup & Odds Generation:** Two opposing countries (1 Allied Coalition vs. 1 Iron Pact) and a massive procedural biome map are selected. Pre-battle odds are calculated from each country's **Current Battle Power** and **Win/Loss Record**.
2. **Pre-Battle Intel & Initial Wager:** The player inspects country stats, win streaks, and theater details; optionally buys **Scouting Intel** to peek at the hidden RNG roll; and places an **Initial Bet** (plus optional Prop Bets).
3. **Procedural Map & Epic Force Generation:**
   - A huge map (`256x256` to `512x512` tiles) generates with biome districts, roads, destructible civilian/commercial structures, vehicles, and opposing **Military Base** complexes.
   - Each country's force budget is calculated using its Battle Power modified by a **±25% RNG roll**, spawning **hundreds of unique national units** (plus limited Allied Exchange units) organized into Battle Groups.
4. **Real-Time Battle, Camera Control & Live Windows:**
   - The player freely pans and zooms between **Strategic Theater View** (entire frontlines) and **Tactical Close-Up** (individual firefights and explosions).
   - **2–3 Tactical Intervention Windows:** The player may spend Credits to trigger a small, historically themed nudge.
   - **2–3 Live Betting Windows:** Combat briefly slows (e.g., `0.25x` speed) while the player is offered dynamic mid-battle wagers as odds fluctuate with battlefield momentum.
5. **Victory & Total Annihilation:** The battle ends when one side's **Military Base structures AND all combat units are completely wiped from the map**.
6. **Payouts & Persistent World Update:**
   - Winning bets pay out; persistent **Country Win/Loss ratios** update.
   - Winning countries gain **Battle Power** (spawning even more units in future wars); losing countries lose a small amount of Battle Power.
7. **Intermission / Side Games Hub:** The player visits the Upgrade Shop, War Room, or **Officers' Mess Casino (Blackjack, Roulette, Prize Wheel)** before queuing the next battle.

## 4. Factions, Countries & Historical Battle Power (HBP)

Each country belongs to one of two global coalitions and starts with a baseline **Historical Battle Power (HBP)** on a **100–1000 scale**, derived from historical military standing, industrial capacity, doctrine, and force projection.

### Team 1: Allied Coalition ("Good Guys")

| Country | Starting HBP | Target Unit Count Range (with ±25% RNG) | Historical Basis & Doctrine |
| :--- | :---: | :---: | :--- |
| **United States** | 920 | ~240 – 400 units | Global expeditionary logistics, air superiority, combined-arms armor. |
| **United Kingdom** | 760 | ~195 – 325 units | Naval/air precision, elite expeditionary infantry, radar/intel heritage. |
| **France** | 740 | ~190 – 315 units | Rapid-deployment mechanized forces, mobile artillery, agile air doctrine. |
| **Germany** | 730 | ~185 – 310 units | Heavy armored spearheads, precision engineering, disciplined anti-air defense. |
| **Japan** | 690 | ~175 – 295 units | High-tech defense systems, advanced interceptors, disciplined defensive lines. |
| **Canada** | 580 | ~145 – 245 units | Resilient light/mechanized infantry, armored recon, coalition fire support. |

### Team 2: Iron Pact ("Bad Guys")

| Country | Starting HBP | Target Unit Count Range (with ±25% RNG) | Historical Basis & Doctrine |
| :--- | :---: | :---: | :--- |
| **Russia** | 880 | ~230 – 385 units | Massed heavy armor, saturation rocket artillery, deep-defense resilience. |
| **China** | 860 | ~250 – 420 units *(cheaper infantry)* | Vast infantry waves, modernizing mechanized armor, heavy missile/air swarms. |
| **Iran** | 640 | ~180 – 300 units *(cheap drones)* | Asymmetric drone swarms, mobile ballistic artillery, fortified defense. |
| **North Korea** | 610 | ~170 – 285 units | Massive artillery barrages, high-volume shock infantry, entrenched bunkers. |
| **Belarus** | 520 | ~135 – 225 units | Soviet-legacy mechanized armor, heavy AA umbrellas, logistical staging. |

### Force Generation & ±25% RNG Formula
Before each battle, a country's effective force budget is rolled:

```csharp
float rngModifier = 1.0f + NextRandomRange(-0.25f, 0.25f);
float effectivePower = country.CurrentBattlePower * rngModifier;
int totalForceBudget = (int)(effectivePower * BudgetMultiplier); // e.g., BudgetMultiplier = 10
```

- Because of the **±25% variance**, a lower-ranked nation (e.g., Canada at 580 rolling `+25%` = **725**) can legitimately out-spawn and upset a higher-ranked nation (e.g., Iran at 640 rolling `-25%` = **480** or Russia at 880 rolling `-25%` = **660**).
- **Battalion Composition:** Instead of spawning random isolated units, the spawner allocates `totalForceBudget` across **4–6 Battle Groups** (e.g., 35% Armor, 25% Infantry, 15% Artillery, 10% Anti-Air, 15% Air Wing), weighted by each country's historical doctrine.

## 5. Epic-Scale Unit Roster, Cultural Design & Allied Exchange

### Standard Unit Archetypes
Every unit tracks: `HP`, `Armor`, `MoveSpeed`, `AttackDamage`, `AttackRange`, `FireRate`, `SplashRadius` (determines crater/building destruction), `TargetType` (`Ground`, `Air`, `Both`), `SpawnCost`, and `VeterancyKills`.

To achieve **epic country-vs-country scale**, units should range from cheap, numerous **Infantry Squads / Drones** (costing 10–25 pts, spawning in dozens) up to heavy **Main Battle Tanks / Artillery** (costing 40–70 pts) and rare **Heavy Bombers / Stealth Fighters** (costing 80–120 pts).

### Country-Specific Unique Units (Full 5–6 Unit Rosters)

| Country | Ground Roster | Air Roster | Signature National Trait |
| :--- | :--- | :--- | :--- |
| **USA** | *Screaming Eagle* (Paratrooper), *M2 Bradley* (IFV), *M1A2 Abrams* (Heavy MBT), *HIMARS* (Precision Rocket) | *F-22 Raptor* (Stealth Fighter), *B-2 Spirit* (Heavy Bomber), *AH-64 Apache* (Gunship) | **Shock & Awe:** Bombers deal +30% structural damage to bases; HIMARS has extreme precision. |
| **UK** | *Royal Marine* (Rifle Squad), *SAS Commando* (Stealth), *Challenger III* (Siege MBT), *AS-90* (Howitzer) | *Eurofighter Typhoon* (Interceptor), *Harrier* (VTOL Strike) | **Stiff Upper Lip:** +15% armor when defending within own base/home sector. |
| **France** | *Foreign Legion* (Shock Infantry), *AMX-10RC* (Recon), *Leclerc* (Fast MBT), *CAESAR* (Mobile Artillery) | *Dassault Rafale* (Multi-role), *Eurocopter Tigre* (Attack Heli) | **Rapid Maneuver:** +20% movement speed on road tiles; fast artillery redeployment. |
| **Germany** | *Panzergrenadier* (Mech Infantry), *Leopard 2A7* (Precision MBT), *Gepard* (Twin-AA), *PzH 2000* (Artillery) | *Tornado IDS* (Strike Jet), *Eurofighter* (Air Superiority) | **Krupp Steel:** Higher accuracy and +20% anti-armor penetration. |
| **Japan** | *JGSDF Rifleman*, *Type 16* (Wheeled Tank), *Type 10* (Fast MBT), *SAM-4* (Missile AA) | *F-2 Viper Zero* (Strike), *F-15J* (Interceptor) | **Mecha-Precision:** +15% faster reload rate and target acquisition. |
| **Canada** | *PPCLI Infantry*, *JTF-2* (Sniper Squad), *LAV-6* (Recon IFV), *Leopard 2A4M* (Support MBT) | *CF-18 Hornet* (Strike Fighter), *CH-146 Griffon* (Scout Heli) | **Peacekeeper Grit:** +20% vision range; immune to weather/mud movement penalties. |
| **Russia** | *Conscript Wave* (Cheap Infantry), *BMP-3* (IFV), *T-90M* (Heavy MBT), *BM-21 Grad* (Rocket Salvo), *Pantsir-S1* (AA) | *Su-57 Felon* (Fighter), *Mi-24 Hind* (Armored Gunship), *Tu-160* (Heavy Bomber) | **Massed Barrage:** Rocket artillery fires wide AoE salvos that flatten buildings and roads. |
| **China** | *PLA Shock Wave* (Swarm Infantry), *ZBD-04* (IFV), *Type 99A* (MBT), *PHL-03* (Long-Range Rocket) | *J-20 Mighty Dragon* (Stealth), *Wing Loong* (Strike Drone) | **Swarm Logistics:** Infantry squads cost 20% less budget, swelling frontlines. |
| **Iran** | *Basij Militia* (Light Infantry), *Zulfiqar* (Light MBT), *Fajr-5* (Mobile Rocket), *Bavar-373* (SAM) | *Shahed Swarm* (Cheap Kamikaze Drones), *F-14A* (Legacy Interceptor) | **Asymmetric Attrition:** Drones overwhelm AA defenses and damage structures cheaply. |
| **North Korea** | *Shock Infantry*, *Chonma-ho* (Legacy MBT), *Koksan* (Super-Heavy Artillery), *KN-06* (AA) | *MiG-29 Fulcrum* (Interceptor), *An-2* (Low-flying Paratroop Drop) | **Artillery Doctrine:** +25% artillery range and splash radius; slower tank movement. |
| **Belarus** | *Motorized Rifles*, *T-72B3* (Refit MBT), *Polonez* (Rocket Artillery), *Tor-M2* (Heavy AA) | *Su-25 Frogfoot* (Close Air Support), *Mi-8* (Assault Heli) | **Iron Umbrella:** Strong anti-air aura protecting nearby armored columns. |

### Allied Exchange Mechanic
- During force generation, **10%–15% of a country's spawn budget** (1–2 dedicated Allied Battle Groups) is filled by a **random ally from the same coalition** (e.g., USA borrowing German *Gepard* AA, or Iran borrowing Russian *Mi-24 Hind* gunships).
- Allied Exchange units retain their home nation's stats and badge icon, creating exciting mixed-arms surprises.

## 6. Player-Battle Interactions (Historical War Facts)

During a battle, the player gets **2–3 limited interaction windows** to spend Credits on small, historically inspired tactical nudges. These **cannot directly command units**—they tip the odds slightly on a chosen map sector.

| Intervention Name | Historical Inspiration | Gameplay Effect | Suggested Cost |
| :--- | :--- | :--- | :---: |
| **Operation Fortitude** | WWII *Ghost Army* inflatable tanks & fake radio traffic | Spawns 8–12 zero-damage decoy tanks on a flank for 15s, drawing enemy artillery and air fire away from real troops. | 150 Cr |
| **Enigma Intercept** | *Bletchley Park* codebreaking | Reveals enemy Battle Group paths and grants your backed side +10% accuracy for 15s. | 200 Cr |
| **Rasputitsa (Mud Season)** | Eastern Front seasonal mud bogging down armor | Coats a large map sector in mud for 20s, slowing heavy ground vehicles by 45% (air units unaffected). | 250 Cr |
| **Berlin Airlift** | 1948–49 Allied air supply drop | Drops 3 parachute supply crates onto friendly forces, restoring 15% HP to units in radius. | 300 Cr |
| **Doolittle Morale Strike** | 1942 symbolic long-range air raid | Triggers an off-map bomber pass on enemy rear structures; boosts friendly fire rate +10% for 10s. | 400 Cr |
| **Operation Bodyguard** | WWII strategic deception & signal jamming | Scrambles enemy targeting in a sector for 12s, increasing artillery/missile scatter radius. | 225 Cr |
| **Scorched Earth** | Classic defensive infrastructure denial | Detonates a targeted road/bridge choke point, creating deep craters that force armored columns to reroute. | 175 Cr |
| **Operation Mincemeat** | 1943 planted false intelligence | Tricks an enemy Battle Group into diverting toward a decoy sector for 15s, splitting their frontline. | 275 Cr |
| **Window / Chaff Drop** | WWII aluminum foil radar countermeasures | Blinds enemy Anti-Air turrets in a target zone for 12s, letting bombers slip through. | 325 Cr |
| **Navajo Code Talkers** | WWII unbreakable battlefield radio comms | Prevents enemy jamming/debuffs on your backed side and speeds up unit target switching for 20s. | 200 Cr |

## 7. Betting System, Live Odds & Economy

### Pre-Battle Odds Calculation
Odds derive from each country's **Effective Rating** (`CurrentBattlePower` + recent Win/Loss streak modifier):

```csharp
float winProbA = ratingA / (ratingA + ratingB);
float decimalOddsA = Math.Clamp((1.0f / winProbA) * (1.0f - HouseEdge), 1.10f, 12.00f);
```
*(Recommended `HouseEdge`: `0.05f` / 5%.)*

### Live In-Battle Wagering (2–3 Windows)
At ~25%, ~50%, and ~75% estimated battle progression (or fixed intervals like 45s, 90s, 135s), the game prompts a **Live Wager Window** (slowing simulation to `0.25x` speed for 10 seconds):
- **Live Momentum Score** is computed from:
  - `RemainingUnitValueRatio` (50% weight)
  - `BaseHealthRatio` (35% weight)
  - `MapControl / StructuresDestroyed` (15% weight)
- If your backed side is **winning**, live odds tighten (e.g., `2.40x` → `1.30x`).
- If your backed side is **losing**, live odds spike (e.g., `1.80x` → `4.75x`), tempting high-risk comeback bets or hedging.

### Currency Sinks ("Why Win Prize Money?")
1. **Intervention Arsenal:** Unlock higher-tier historical interventions and upgrade their radius/duration.
2. **Pre-Battle Intel & Scouting:** Pay Credits before locking your bet to narrow the hidden `±25%` RNG range (e.g., *"Sat-Recon: Russia rolled between +10% and +25% today"*).
3. **VIP High-Roller Tiers & Prop Bets:** Unlock higher max bet caps and side-props (*First Base Structure Destroyed*, *Total Map Destruction > 75%*, *Underdog Upset Bonus*, *MVP Unit Survival*).
4. **War Room HQ & Cosmetics:** Unlock retro CRT shaders, custom HUD metallic themes, historical war medals, and golden unit trim.
5. **Emergency Bailout / Loan Shark:** If bankroll hits `0`, take a high-interest loan (e.g., 500 Credits, 20% vig deducted from next wins) or grind seed money in Side Games.

## 8. Between-Battle Side Games (Officers' Mess)

Accessible between matches so players can gamble for extra Credits to fund battle interventions and bigger wagers:

1. **Blackjack:** Standard 52-card shoe, Hit / Stand / Double Down. Blackjack pays `3:2`, Dealer stands on 17.
2. **Roulette:** European single-zero wheel (0–36) supporting Red/Black, Odd/Even (`1:1`), Dozens (`2:1`), and Straight-up numbers (`35:1`).
3. **Command Prize Wheel:** 12-segment spin wheel with fixed entry fee (e.g., 100 Credits). Segments: `2x Credits`, `5x Jackpot`, `Free Intervention Token`, `Free Intel Pass`, `0.5x Refund`, `Bust`.

## 9. Visuals, Large Procedural Maps, Camera Zoom & Destruction

### Art Direction: *Red Alert 2* Style
- **Perspective:** 2.5D Isometric or angled Top-Down pixel/sprite art.
- **Visual Clarity:** High-contrast team colors (Allied Blue/Gold vs. Pact Red/Crimson), crisp unit silhouettes, rotating tank turrets, muzzle flashes, tracer rounds, voxel-style explosions, smoke plumes, and persistent crater decals.
- **UI Aesthetic:** Chunky metallic/military-industrial sidebar HUD with live interactive mini-map, odds ticker, and CRT-style battalion readouts.

### Large-Scale Map & Dynamic Camera System
- **Map Size:** `256 x 256` up to `512 x 512` tiles (e.g., `8192 x 8192` to `16384 x 16384` world pixels)—large enough for multi-front armored advances, flanking maneuvers, and sprawling cities.
- **Smooth Camera Zoom & Pan:**
  - **Zoom Out (Strategic Theater View, `0.15x – 0.35x`):** See vast swathes of the map, entire armored columns moving along highways, bombing runs, and frontline clashes at a glance. At far zoom, render crisp tactical icons/health bars or simplified silhouettes for readability.
  - **Zoom In (Tactical Close-Up, `1.0x – 2.5x`):** Watch individual infantry squads taking cover, tank turrets tracking targets, cars exploding, and buildings collapsing brick-by-brick.
  - **Controls:** Mouse-wheel zoom toward cursor, WASD / Middle-Mouse drag panning, clickable Minimap jump, and an optional **"Action Cam" toggle** that smoothly pans to the highest-intensity firefight.

### Procedural Map Biomes & District Generation (5 Types)
Instead of pure random noise, generate **connected districts** (Highways → City Centers → Suburbs → Outskirts → Military Bases):

| Biome | Visual Palette | Typical Props & Destructible Structures |
| :--- | :--- | :--- |
| **Urban** | Concrete gray, asphalt, neon | Multi-story apartment blocks, office towers, 4-lane intersections, streetlights, parked cars |
| **Space / Lunar** | Regolith gray, deep starfield, cyan | Pressurized habitat domes, solar arrays, rover tracks, oxygen tanks (explosive!), landing pads |
| **Forest** | Deep pine greens, dirt trails | Dense tree clusters (burnable/crushable), logging cabins, wooden bridges, boulders, watchtowers |
| **Commercial** | Paved lots, bright signage | Shopping malls, massive warehouses, shipping containers, gas stations (chain-reaction explosions!), trucks |
| **Suburban** | Lawns, cul-de-sacs, sidewalks | Single-family houses, picket fences, backyard pools, school buses, sedans |

### 100% Destructible Environment Rules
- **Every tile, prop, and structure has HP:**
  - **Roads/Terrain:** Crack into craters; heavy explosions scorch the ground.
  - **Civilian Vehicles & Gas Stations:** Explode when damaged, dealing minor AoE splash damage to nearby infantry/structures.
  - **Trees & Fences:** Catch fire or flatten under tank treads.
  - **Buildings/Malls/Warehouses:** Transition through damaged sprite states (cracked → burning → collapsed rubble pile).
- **Military Bases (Win Condition Targets):** Placed on opposite corners/quadrants of the large map, fortified with:
  - **Command Center** (Massive HP, primary anchor)
  - **War Factory / Barracks** (Repairs/buffs nearby ground units)
  - **Airfield / Helipad** (Launches/rearms air sorties)
  - **Base Defense Turrets** (4–8 automated pillboxes, pillbox bunkers, and SAM sites)
- **Victory Rule:** A side wins only when **all enemy combat units AND all enemy Military Base structures** are destroyed.

## 10. Persistence & Dynamic World Simulation

Save state after every battle to `save_data.json`:

```json
{
  "player": {
    "credits": 2500,
    "debt": 0,
    "totalWagered": 12400,
    "totalWon": 14100,
    "unlockedInterventions": ["operation_fortitude", "enigma_intercept", "rasputitsa"],
    "vipTier": 2
  },
  "countries": {
    "USA": { "faction": "Allied", "basePower": 920, "currentPower": 945, "wins": 6, "losses": 2 },
    "Russia": { "faction": "Pact", "basePower": 880, "currentPower": 865, "wins": 4, "losses": 4 }
  },
  "matchHistory": [
    { "winner": "USA", "loser": "Russia", "biome": "Urban", "upset": false, "destructionPct": 78.4 }
  ]
}
```

### Post-Battle Power Drift
- **Winner:** `CurrentPower += clamp(10 + UnderdogBonus, 10, 35)` (capped at `1300`). Higher power directly spawns larger armies in future battles.
- **Loser:** `CurrentPower -= clamp(5, 5, 15)` (floored at `300`) so losing nations field slightly fewer units without becoming permanently unviable.

## 11. Suggested C# Project Structure

```text
WarSimBettor/
├── WarSimBettor.sln
├── src/
│   ├── WarSimBettor.Core/          # Pure C# simulation (no MonoGame dependency)
│   │   ├── Models/                 # Country, UnitDef, StructureDef, Tile, PlayerProfile
│   │   ├── Simulation/             # BattleSim, SpatialGrid, BattalionAI, CombatResolver
│   │   ├── MapGen/                 # BiomeGenerator, DistrictBuilder, BasePlacer
│   │   ├── Economy/                # OddsCalculator, BettingEngine, Interventions, CasinoGames
│   │   └── Persistence/            # SaveManager (System.Text.Json)
│   └── WarSimBettor.Game/          # MonoGame DesktopGL client
│       ├── Camera/                 # Camera2D (Zoom/Pan/FrustumCulling/ActionCam)
│       ├── Rendering/              # MapRenderer, UnitRenderer, ParticleSystem, DecalLayer
│       ├── UI/                     # RedAlertSidebar, BettingModal, CasinoHub, Minimap
│       └── Audio/                  # SfxPoolManager
└── data/                           # JSON configs for countries, units, and interventions
```

## 12. AI Creative Sandbox & Emergent Fun (Open-Ended Guidance)

> **Note to the VS Code AI:** Beyond the strict requirements above, you are encouraged to be creative and add emergent, fun details that make watching 500+ units blow up a destructible city unforgettable—as long as they respect the player's low-control betting premise:
- **Chain-Reaction Chaos:** Make gas stations, fuel depots, and lunar oxygen tanks detonate in multi-stage fireballs that can wipe out careless squads passing nearby.
- **Unit Veterancy:** Units that survive and score kills earn Red Alert-style **Veterancy Chevrons** (Veteran → Elite), gaining subtle fire-rate/HP boosts and a visible star icon.
- **War Correspondent News Ticker:** A scrolling CRT ticker at the bottom of the screen reporting live absurdity (*"BREAKING: Canadian JTF-2 snipers hold off Russian armored column in suburban cul-de-sac; Mall food court confirmed destroyed"*).
- **Wreckage & Salvage:** Destroyed tanks leave smoking hulks on the battlefield; planes spiral down in flames before crashing into buildings.
- **Dynamic Weather / Time-of-Day:** Occasional night battles with glowing tracer rounds, headlights, and searchlights, or rainstorms that heighten the atmosphere.

## 13. Implementation Roadmap (For AI-Assisted Development)

Use these sequential milestones when prompting your AI in VS Code:

1. **Phase 1 — Solution Scaffold & Core Data Models:** Create the `.NET 8` + `MonoGame.Framework.DesktopGL` solution (`WarSimBettor.Core` + `WarSimBettor.Game`), data models (`Country`, `Unit`, `Structure`, `Tile`, `PlayerProfile`), JSON country/unit configs, and `SaveManager`.
2. **Phase 2 — Large Procedural Destructible Map & Camera2D:** Implement `Camera2D` (smooth zoom `0.15x`–`2.5x`, pan, frustum culling, minimap), the `256x256+` district-based biome generator (Urban, Space, Forest, Commercial, Suburban), Military Base layouts, and destructible tile/building/vehicle HP states.
3. **Phase 3 — Epic-Scale Simulation & Spatial Grid:** Implement the `SpatialGrid`, Battalion spawner (`±25%` RNG + Allied Exchange for 150–400+ units per side), autonomous Battle Group AI, pooled projectiles/particles, and total-annihilation win detection.
4. **Phase 4 — Betting Engine & Historical Interventions:** Build pre-battle odds, Scouting Intel, the 2–3 Live Wager windows with momentum-based odds, and the 10 historical tactical interventions.
5. **Phase 5 — Officers' Mess Side Games Hub:** Implement Blackjack, Roulette, and the Command Prize Wheel sharing the persistent `Credits` balance and Loan Shark bailout.
6. **Phase 6 — Red Alert 2 Polish & Creative Extras:** Add sprite/decal polish, explosion audio pooling, CRT/sidebar UI styling, Veterancy chevrons, News Ticker, and War Room cosmetics.
7. **Phase 7 — Coalition Campaign & War Room Arsenal:** Rotate matchups across the country roster and persist every country's results; spend the reserved 10–15% force budget on allied exchange units; expose all ten interventions through `1`–`0`; and add an intermission arsenal for unlocking interventions, buying single-use tokens, and stocking scouting intel passes.