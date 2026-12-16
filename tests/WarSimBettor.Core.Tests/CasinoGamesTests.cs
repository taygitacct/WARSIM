using WarSimBettor.Core.Economy;
using WarSimBettor.Core.Data;
using WarSimBettor.Core.MapGen;
using WarSimBettor.Core.Models;
using WarSimBettor.Core.Simulation;

namespace WarSimBettor.Core.Tests;

public sealed class CasinoGamesTests
{
    [Fact]
    public void LoanSharkGrantsOneLoanAndRepaysPrincipalPlusVigFromWinnings()
    {
        var player = new PlayerProfile { Credits = 0 };
        var loanShark = new LoanShark();

        Assert.True(loanShark.TakeLoan(player));
        Assert.Equal(500, player.Credits);
        Assert.Equal(600, player.Debt);
        Assert.False(loanShark.TakeLoan(player));

        player.Credits = 0;
        Assert.Equal(0, CasinoPayout.Credit(player, 500));
        Assert.Equal(0, player.Credits);
        Assert.Equal(100, player.Debt);
        Assert.Equal(100, CasinoPayout.Credit(player, 200));
        Assert.Equal(100, player.Credits);
        Assert.Equal(0, player.Debt);
    }

    [Fact]
    public void RouletteRejectsUnfundedWagerWithoutChangingPlayerBalance()
    {
        var player = new PlayerProfile { Credits = 50 };
        var roulette = new RouletteGame(player, seed: 1);

        var result = roulette.Spin(new RouletteBet(RouletteBetType.Red, 100));

        Assert.Null(result);
        Assert.Equal(50, player.Credits);
        Assert.Equal(0, player.TotalWagered);
    }

    [Fact]
    public void PrizeWheelChargesItsEntryFeeAndReturnsAValidSegment()
    {
        var player = new PlayerProfile { Credits = 1000 };
        var wheel = new PrizeWheelGame(player, seed: 7);

        var result = wheel.Spin();

        Assert.NotNull(result);
        Assert.Contains(result!.Prize, Enum.GetValues<PrizeType>());
        Assert.Equal(100, player.TotalWagered);
        Assert.InRange(player.Credits, 0, 1400);
    }

    [Fact]
    public void BlackjackStakeIsDebitedAndRoundCanOnlyActWhilePlayerTurnIsOpen()
    {
        var player = new PlayerProfile { Credits = 1000 };
        var blackjack = new BlackjackGame(player, seed: 42);

        Assert.True(blackjack.StartRound(100));
        Assert.Equal(100, player.TotalWagered);
        Assert.InRange(player.Credits, 900, 1150);
        Assert.NotEqual(BlackjackStatus.Idle, blackjack.Status);

        if (blackjack.Status == BlackjackStatus.PlayerTurn)
        {
            Assert.True(blackjack.Hit());
            if (blackjack.Status == BlackjackStatus.PlayerTurn)
            {
                Assert.True(blackjack.Stand());
            }

            Assert.False(blackjack.Hit());
        }
        else
        {
            Assert.False(blackjack.Stand());
        }
    }

    [Fact]
    public void BattleAnalyticsTracksEliminationsAndUnitCostLosses()
    {
        var allied = new Country
        {
            Id = "ALLY",
            Name = "Allied",
            Faction = Faction.Allied,
            BasePower = 2,
            CurrentPower = 2,
            Doctrine = "Test",
            SignatureTrait = "Test"
        };
        var pact = new Country
        {
            Id = "PACT",
            Name = "Pact",
            Faction = Faction.Pact,
            BasePower = 1,
            CurrentPower = 1,
            Doctrine = "Test",
            SignatureTrait = "Test"
        };
        var definition = new UnitDefinition
        {
            Id = "test_unit",
            Name = "Test Unit",
            CountryId = allied.Id,
            Role = UnitRole.Infantry,
            TargetType = UnitTargetType.Both,
            HitPoints = 10,
            AttackDamage = 100,
            AttackRange = 100,
            FireRate = 0.1f,
            SpawnCost = 1
        };
        var pactDefinition = new UnitDefinition
        {
            Id = "pact_unit",
            Name = "Pact Unit",
            CountryId = pact.Id,
            Role = UnitRole.Infantry,
            TargetType = UnitTargetType.Both,
            HitPoints = 10,
            AttackDamage = 100,
            AttackRange = 100,
            FireRate = 0.1f,
            SpawnCost = 1
        };
        var battle = new BattleSimulator(
            new BattleMap(64, 64),
            [allied, pact],
            [definition, pactDefinition],
            seed: 1);

        battle.Update(1);
        var stats = battle.GetAnalyticsSnapshot();

        Assert.True(stats.AlliedKills > 0);
        Assert.True(stats.PactLosses > 0);
        Assert.Equal(stats.PactLosses, stats.PactUnitCostLost);
        Assert.True(stats.DurationSeconds > 0);
    }

    [Fact]
    public void BattleAnalyticsTracksUnitDistanceAndOccupiedGround()
    {
        var allied = new Country
        {
            Id = "ALLY",
            Name = "Allied",
            Faction = Faction.Allied,
            BasePower = 1,
            CurrentPower = 1,
            Doctrine = "Test",
            SignatureTrait = "Test"
        };
        var pact = new Country
        {
            Id = "PACT",
            Name = "Pact",
            Faction = Faction.Pact,
            BasePower = 1,
            CurrentPower = 1,
            Doctrine = "Test",
            SignatureTrait = "Test"
        };
        var unitDefinitions = new[]
        {
            new UnitDefinition
            {
                Id = "allied_unit",
                Name = "Allied Unit",
                CountryId = allied.Id,
                Role = UnitRole.Infantry,
                TargetType = UnitTargetType.Ground,
                HitPoints = 100,
                MoveSpeed = 1,
                AttackDamage = 1,
                AttackRange = 0.1f,
                FireRate = 10,
                SpawnCost = 5
            },
            new UnitDefinition
            {
                Id = "pact_unit",
                Name = "Pact Unit",
                CountryId = pact.Id,
                Role = UnitRole.Infantry,
                TargetType = UnitTargetType.Ground,
                HitPoints = 100,
                MoveSpeed = 1,
                AttackDamage = 1,
                AttackRange = 0.1f,
                FireRate = 10,
                SpawnCost = 5
            }
        };
        var battle = new BattleSimulator(
            new BattleMap(64, 64),
            [allied, pact],
            unitDefinitions,
            seed: 11);

        battle.Update(1);
        var stats = battle.GetAnalyticsSnapshot();

        Assert.True(stats.AlliedDistanceTravelled > 0);
        Assert.True(stats.PactDistanceTravelled > 0);
        Assert.True(stats.AlliedGroundCellsHeld > 0);
        Assert.True(stats.PactGroundCellsHeld > 0);
    }

    [Fact]
    public void VeterancyPromotionsGrantHealthAtVeteranAndEliteRanks()
    {
        var unit = new SimUnit
        {
            Id = 1,
            Definition = new UnitDefinition
            {
                Id = "veteran_test",
                Name = "Veteran Test",
                CountryId = "ALLY",
                Role = UnitRole.Armor,
                TargetType = UnitTargetType.Both,
                HitPoints = 100
            },
            Faction = Faction.Allied,
            HitPoints = 50,
            MaxHitPoints = 100
        };

        unit.RecordKill();
        unit.RecordKill();
        Assert.Equal(0, unit.VeterancyLevel);
        Assert.Equal(100, unit.MaxHitPoints);
        Assert.Equal(50, unit.HitPoints);

        unit.RecordKill();
        Assert.Equal(1, unit.VeterancyLevel);
        Assert.Equal(110, unit.MaxHitPoints);
        Assert.Equal(60, unit.HitPoints);

        for (var kill = 0; kill < 5; kill++)
        {
            unit.RecordKill();
        }

        Assert.Equal(2, unit.VeterancyLevel);
        Assert.Equal(121, unit.MaxHitPoints);
        Assert.Equal(71, unit.HitPoints);
    }

    [Fact]
    public void ArsenalPurchasesPersistUnlocksTokensAndIntelPasses()
    {
        var player = new PlayerProfile { Credits = 1000 };
        var intervention = new Intervention
        {
            Id = "test_intervention",
            Name = "Test Intervention",
            HistoricalBasis = "Test",
            Effect = "Test effect",
            Cost = 300
        };
        var shop = new ArsenalShop();

        Assert.False(shop.TryBuyInterventionToken(player, intervention));
        Assert.Equal(1000, player.Credits);
        Assert.True(shop.TryUnlockIntervention(player, intervention));
        Assert.Equal(400, player.Credits);
        Assert.False(shop.TryUnlockIntervention(player, intervention));
        Assert.True(shop.TryBuyInterventionToken(player, intervention));
        Assert.Equal(200, player.Credits);
        Assert.Equal([intervention.Id], player.OwnedInterventionTokens);
        Assert.True(shop.TryBuyIntelPass(player));
        Assert.Equal(50, player.Credits);
        Assert.True(new ScoutingIntel().Purchase(player, 150));
        Assert.Equal(0, player.IntelPasses);
        Assert.Equal(50, player.Credits);
    }

    [Fact]
    public void WarRoomCosmeticsRequireCreditsAndCanBeEquipped()
    {
        var player = new PlayerProfile { Credits = 499 };
        var shop = new ArsenalShop();

        Assert.False(shop.TryUnlockWarRoomCosmetic(player, "arctic"));
        Assert.Equal(499, player.Credits);

        player.Credits = 1000;
        Assert.True(shop.TryUnlockWarRoomCosmetic(player, "arctic"));
        Assert.Equal(500, player.Credits);
        Assert.True(shop.TrySelectWarRoomCosmetic(player, "arctic"));
        Assert.Equal("arctic", player.ActiveWarRoomCosmetic);
        Assert.True(shop.TrySelectWarRoomCosmetic(player, "standard"));
        Assert.Equal("standard", player.ActiveWarRoomCosmetic);
        Assert.False(shop.TrySelectWarRoomCosmetic(player, "unknown"));
    }

    [Fact]
    public void AlliedExchangeUsesTheReservedBudgetAndReceivesCoalitionBattleGroups()
    {
        static Country MakeCountry(string id, Faction faction) => new()
        {
            Id = id,
            Name = id,
            Faction = faction,
            BasePower = 10,
            CurrentPower = 10,
            Doctrine = "Test",
            SignatureTrait = "Test"
        };

        static UnitDefinition MakeUnit(string id, string countryId) => new()
        {
            Id = id,
            Name = id,
            CountryId = countryId,
            Role = UnitRole.Armor,
            TargetType = UnitTargetType.Both,
            HitPoints = 10,
            AttackDamage = 1,
            AttackRange = 1,
            FireRate = 1,
            SpawnCost = 1
        };

        var allied = MakeCountry("ALLY", Faction.Allied);
        var alliedPartner = MakeCountry("ALLY_PARTNER", Faction.Allied);
        var pact = MakeCountry("PACT", Faction.Pact);
        var battle = new BattleSimulator(
            new BattleMap(64, 64),
            [allied, pact],
            [
                MakeUnit("allied_unit", allied.Id),
                MakeUnit("exchange_unit", alliedPartner.Id),
                MakeUnit("pact_unit", pact.Id)
            ],
            seed: 1,
            allCountries: [allied, alliedPartner, pact]);

        var alliedBudget = battle.Units.Count(unit => unit.Faction == Faction.Allied);
        var expectedExchangeUnits = (int)(alliedBudget * 0.12f);
        var exchangeUnits = battle.Units.Where(unit => unit.Definition.Id == "exchange_unit").ToArray();

        Assert.Equal(expectedExchangeUnits, exchangeUnits.Length);
        Assert.All(exchangeUnits, unit => Assert.Equal(Faction.Allied, unit.Faction));
        Assert.All(exchangeUnits, unit => Assert.InRange(unit.BattleGroup, 6, 11));
        Assert.Equal(battle.Units.Count, battle.Units.Select(unit => unit.Id).Distinct().Count());
    }

    [Fact]
    public void EveryCountryHasItsOwnFullUnitRoster()
    {
        var dataPath = Path.Combine(AppContext.BaseDirectory, "data");
        var loader = new DataLoader();
        var countries = loader.LoadCountries(Path.Combine(dataPath, "countries.json"));
        var units = loader.LoadUnits(Path.Combine(dataPath, "units.json"));

        foreach (var country in countries)
        {
            var roster = units.Where(unit => unit.CountryId == country.Id).ToArray();
            Assert.InRange(roster.Length, 5, 8);
            Assert.True(roster.Select(unit => unit.Role).Distinct().Count() >= 5);
        }

        Assert.Equal(units.Count, units.Select(unit => unit.Id).Distinct().Count());
    }

    [Fact]
    public void BiomeGeneratorCreatesAllDistrictsAndDestructibleCivilianProps()
    {
        var map = new BiomeGenerator().Generate(seed: 31_415);

        Assert.All(
            Enum.GetValues<BiomeType>(),
            biome => Assert.Contains(map.Tiles, tile => tile.Biome == biome));
        Assert.True(map.Structures.Count > 50);
        Assert.Contains(map.Structures, structure => structure.IsExplosive);
        Assert.Equal(2, map.Structures.Count(structure =>
            structure.IsMilitaryTarget && structure.Id.EndsWith("_command", StringComparison.Ordinal)));
        Assert.All(map.Structures, structure => Assert.True(structure.MaxHitPoints > 0));
    }

    [Fact]
    public void GroundOnlyUnitsDoNotTargetEnemyAircraft()
    {
        static Country MakeCountry(string id, Faction faction) => new()
        {
            Id = id,
            Name = id,
            Faction = faction,
            BasePower = 1,
            CurrentPower = 1,
            Doctrine = "Test",
            SignatureTrait = "Test"
        };

        var allied = MakeCountry("ALLY", Faction.Allied);
        var pact = MakeCountry("PACT", Faction.Pact);
        var groundUnit = new UnitDefinition
        {
            Id = "ground",
            Name = "Ground unit",
            CountryId = allied.Id,
            Role = UnitRole.Infantry,
            TargetType = UnitTargetType.Ground,
            HitPoints = 1000,
            AttackDamage = 20,
            AttackRange = 2,
            FireRate = 1,
            SpawnCost = 1
        };
        var airUnit = new UnitDefinition
        {
            Id = "air",
            Name = "Aircraft",
            CountryId = pact.Id,
            Role = UnitRole.AirSuperiority,
            TargetType = UnitTargetType.Both,
            HitPoints = 1000,
            AttackDamage = 20,
            AttackRange = 2,
            FireRate = 1,
            SpawnCost = 1
        };
        var battle = new BattleSimulator(
            new BattleMap(64, 64),
            [allied, pact],
            [groundUnit, airUnit],
            seed: 5);

        foreach (var unit in battle.Units)
        {
            unit.X = unit.Faction == Faction.Allied ? 5 : 58;
            unit.Y = unit.Faction == Faction.Allied ? 5 : 58;
        }

        var attacker = battle.Units.First(unit => unit.Faction == Faction.Allied);
        var aircraft = battle.Units.First(unit => unit.Faction == Faction.Pact);
        attacker.X = 30;
        attacker.Y = 30;
        aircraft.X = 31;
        aircraft.Y = 30;

        battle.Update(0.1f);

        Assert.Equal(1000, aircraft.HitPoints);
    }

    [Fact]
    public void UnitsContinueAdvancingTowardEnemyBaseWhileEngagingNearbyEnemies()
    {
        var setup = CreateBattleWithCommandCenters();
        setup.Battle.Units.Add(CreateTestUnit(
            id: 1,
            setup.AlliedUnit,
            Faction.Allied,
            x: 30,
            y: 30));
        setup.Battle.Units.Add(CreateTestUnit(
            id: 2,
            setup.PactUnit,
            Faction.Pact,
            x: 32,
            y: 30));

        setup.Battle.Update(1);

        var alliedUnit = setup.Battle.Units.Single(unit => unit.Faction == Faction.Allied);
        var pactUnit = setup.Battle.Units.Single(unit => unit.Faction == Faction.Pact);
        Assert.True(alliedUnit.X > 30);
        Assert.True(pactUnit.X < 32);
        Assert.True(alliedUnit.HitPoints < alliedUnit.MaxHitPoints);
        Assert.True(pactUnit.HitPoints < pactUnit.MaxHitPoints);
        Assert.Equal(BattleStatus.Running, setup.Battle.Status);
    }

    [Fact]
    public void UnitsAtTheEnemyFlankAdvanceTowardTheActualCommandCenter()
    {
        var setup = CreateBattleWithCommandCenters();
        setup.Battle.Units.Add(CreateTestUnit(
            id: 1,
            setup.AlliedUnit,
            Faction.Allied,
            x: 52,
            y: 57));
        setup.Battle.Units.Add(CreateTestUnit(
            id: 2,
            setup.PactUnit,
            Faction.Pact,
            x: 10,
            y: 10));
        var beforeDistance = DistanceToCenter(
            setup.Battle.Units[0],
            setup.PactCommandCenter);

        setup.Battle.Update(0.1f);

        var alliedUnit = setup.Battle.Units.Single(unit => unit.Faction == Faction.Allied);
        Assert.True(DistanceToCenter(alliedUnit, setup.PactCommandCenter) < beforeDistance);
        Assert.True(alliedUnit.X > 52);
    }

    [Fact]
    public void DestroyingCommandCenterImmediatelyDeclaresOpposingVictory()
    {
        var setup = CreateBattleWithCommandCenters();
        setup.PactCommandCenter.HitPoints = 100;
        setup.Battle.Units.Add(CreateTestUnit(
            id: 1,
            setup.AlliedUnit,
            Faction.Allied,
            x: 53,
            y: 57));
        setup.Battle.Units.Add(CreateTestUnit(
            id: 2,
            setup.PactUnit,
            Faction.Pact,
            x: 15,
            y: 15));

        setup.Battle.Update(0.1f);

        Assert.True(setup.PactCommandCenter.IsDestroyed);
        Assert.False(setup.AlliedCommandCenter.IsDestroyed);
        Assert.Equal(BattleStatus.AlliedVictory, setup.Battle.Status);
    }

    [Fact]
    public void SmallGroundGarrisonsRemainNearTheirBaseAndHoldPosition()
    {
        var setup = CreateBattleWithCommandCenters(clearSpawnedUnits: false);
        var groundUnitsByFaction = setup.Battle.Units
            .Where(unit => unit.Faction is Faction.Allied or Faction.Pact)
            .GroupBy(unit => unit.Faction)
            .ToDictionary(group => group.Key, group => group.ToArray());
        var defenders = setup.Battle.Units.Where(unit => unit.IsBaseDefender).ToArray();

        Assert.NotEmpty(defenders.Where(unit => unit.Faction == Faction.Allied));
        Assert.NotEmpty(defenders.Where(unit => unit.Faction == Faction.Pact));
        Assert.All(
            groundUnitsByFaction,
            factionUnits => Assert.Equal(
                Math.Min(
                    factionUnits.Value.Count(unit => unit.Definition.Role == UnitRole.Infantry),
                    Math.Clamp((int)MathF.Ceiling(factionUnits.Value.Length * 0.02f), 1, 4)),
                defenders.Count(unit => unit.Faction == factionUnits.Key)));
        Assert.All(defenders, defender => Assert.Equal(UnitRole.Infantry, defender.Definition.Role));

        var initialPositions = defenders.ToDictionary(
            unit => unit.Id,
            unit => (unit.X, unit.Y));
        setup.Battle.Update(0.1f);

        foreach (var defender in setup.Battle.Units.Where(unit => unit.IsBaseDefender))
        {
            Assert.Equal(initialPositions[defender.Id], (defender.X, defender.Y));
        }
    }

    [Fact]
    public void BaseGarrisonsAreCappedAtFourUnitsPerFaction()
    {
        var setup = CreateBattleWithCommandCenters(
            clearSpawnedUnits: false,
            currentPower: 100);

        Assert.Equal(
            4,
            setup.Battle.Units.Count(unit =>
                unit.Faction == Faction.Allied && unit.IsBaseDefender));
        Assert.Equal(
            4,
            setup.Battle.Units.Count(unit =>
                unit.Faction == Faction.Pact && unit.IsBaseDefender));
    }

    [Fact]
    public void MilitaryBasesAreMirroredAcrossTheMap()
    {
        var map = new BiomeGenerator().Generate(seed: 17);
        var pactStructures = map.Structures
            .Where(structure => structure.Faction == Faction.Pact)
            .ToDictionary(structure => structure.Id["Pact".Length..]);

        foreach (var alliedStructure in map.Structures.Where(
                     structure => structure.Faction == Faction.Allied))
        {
            var pactStructure = pactStructures[alliedStructure.Id["Allied".Length..]];

            Assert.Equal(map.Width - alliedStructure.X - alliedStructure.Width, pactStructure.X);
            Assert.Equal(map.Height - alliedStructure.Y - alliedStructure.Height, pactStructure.Y);
            if (!alliedStructure.IsCommandCenter)
            {
                Assert.Equal(alliedStructure.Name, pactStructure.Name);
            }
            Assert.Equal(alliedStructure.Width, pactStructure.Width);
            Assert.Equal(alliedStructure.Height, pactStructure.Height);
        }
    }

    [Fact]
    public void OpposingUnitsUseMirroredApproachLanes()
    {
        var setup = CreateBattleWithCommandCenters();
        var allied = CreateTestUnit(
            id: 1,
            setup.AlliedUnit,
            Faction.Allied,
            x: 10,
            y: 10);
        var pact = CreateTestUnit(
            id: 2,
            setup.PactUnit,
            Faction.Pact,
            x: 54,
            y: 54);
        setup.Battle.Units.Add(allied);
        setup.Battle.Units.Add(pact);

        setup.Battle.Update(0.1f);

        Assert.Equal(64, allied.X + pact.X, precision: 4);
        Assert.Equal(64, allied.Y + pact.Y, precision: 4);
    }

    [Fact]
    public void EliminatingAllCombatUnitsDestroysTheirBaseAndDeclaresVictory()
    {
        var setup = CreateBattleWithCommandCenters();
        setup.Battle.Units.Add(CreateTestUnit(
            id: 1,
            setup.AlliedUnit,
            Faction.Allied,
            x: 10,
            y: 10,
            isDecoy: true));
        setup.Battle.Units.Add(CreateTestUnit(
            id: 2,
            setup.PactUnit,
            Faction.Pact,
            x: 32,
            y: 32));

        setup.Battle.Update(0.1f);

        Assert.True(setup.AlliedCommandCenter.IsDestroyed);
        Assert.False(setup.PactCommandCenter.IsDestroyed);
        Assert.Equal(BattleStatus.PactVictory, setup.Battle.Status);
        Assert.Equal(1, setup.Battle.Analytics.AlliedStructuresDestroyed);
    }

    [Fact]
    public void ExplosiveCivilianPropsChainDetonateAndCraterNearbyTerrain()
    {
        static Country MakeCountry(string id, Faction faction) => new()
        {
            Id = id,
            Name = id,
            Faction = faction,
            BasePower = 1,
            CurrentPower = 1,
            Doctrine = "Test",
            SignatureTrait = "Test"
        };

        var allied = MakeCountry("ALLY", Faction.Allied);
        var pact = MakeCountry("PACT", Faction.Pact);
        var definitions = new[]
        {
            new UnitDefinition
            {
                Id = "ally_artillery",
                Name = "Allied artillery",
                CountryId = allied.Id,
                Role = UnitRole.Artillery,
                TargetType = UnitTargetType.Both,
                HitPoints = 1000,
                AttackDamage = 200,
                AttackRange = 10,
                FireRate = 1,
                SplashRadius = 2,
                SpawnCost = 1
            },
            new UnitDefinition
            {
                Id = "pact_artillery",
                Name = "Pact artillery",
                CountryId = pact.Id,
                Role = UnitRole.Artillery,
                TargetType = UnitTargetType.Both,
                HitPoints = 1000,
                AttackDamage = 200,
                AttackRange = 10,
                FireRate = 1,
                SplashRadius = 2,
                SpawnCost = 1
            }
        };
        var map = new BattleMap(64, 64);
        var firstTank = new MapStructure
        {
            Id = "fuel_a",
            Name = "Fuel Tank",
            X = 34,
            Y = 32,
            MaxHitPoints = 50,
            HitPoints = 50,
            IsExplosive = true
        };
        var secondTank = new MapStructure
        {
            Id = "fuel_b",
            Name = "Fuel Tank",
            X = 36,
            Y = 32,
            MaxHitPoints = 50,
            HitPoints = 50,
            IsExplosive = true
        };
        map.Structures.Add(firstTank);
        map.Structures.Add(secondTank);
        var battle = new BattleSimulator(map, [allied, pact], definitions, seed: 2);

        foreach (var unit in battle.Units)
        {
            unit.X = unit.Faction == Faction.Allied ? 4 : 60;
            unit.Y = unit.Faction == Faction.Allied ? 4 : 60;
        }

        var alliedAttacker = battle.Units.First(unit => unit.Faction == Faction.Allied);
        var pactAttacker = battle.Units.First(unit => unit.Faction == Faction.Pact);
        var nearbyAlly = battle.Units.First(unit =>
            unit.Faction == Faction.Allied && unit != alliedAttacker);
        var nearbyEnemy = battle.Units.First(unit =>
            unit.Faction == Faction.Pact && unit != pactAttacker);
        alliedAttacker.X = 32;
        alliedAttacker.Y = 32;
        pactAttacker.X = 33;
        pactAttacker.Y = 32;
        nearbyAlly.X = 36;
        nearbyAlly.Y = 34;
        nearbyEnemy.X = 36;
        nearbyEnemy.Y = 34;
        nearbyEnemy.HitPoints = 1;

        battle.Update(0.1f);

        Assert.True(firstTank.IsDestroyed);
        Assert.True(secondTank.IsDestroyed);
        Assert.True(map[36, 32].IsCratered);
        Assert.True(nearbyAlly.HitPoints < nearbyAlly.MaxHitPoints);
        Assert.True(nearbyEnemy.IsDestroyed);
        var analytics = battle.GetAnalyticsSnapshot();
        Assert.Equal(1, analytics.AlliedKills);
        Assert.Equal(1, analytics.PactLosses);
        Assert.Equal(analytics.PactLosses, analytics.PactUnitCostLost);
    }

    [Fact]
    public void MovingArmorFlattensTreesAndFences()
    {
        static Country MakeCountry(string id, Faction faction) => new()
        {
            Id = id,
            Name = id,
            Faction = faction,
            BasePower = 1,
            CurrentPower = 1,
            Doctrine = "Test",
            SignatureTrait = "Test"
        };

        var allied = MakeCountry("ALLY", Faction.Allied);
        var pact = MakeCountry("PACT", Faction.Pact);
        var definitions = new[] { allied, pact }.Select(country => new UnitDefinition
        {
            Id = $"{country.Id}_armor",
            Name = $"{country.Name} armor",
            CountryId = country.Id,
            Role = UnitRole.Armor,
            TargetType = UnitTargetType.Ground,
            HitPoints = 100,
            MoveSpeed = 1,
            AttackDamage = 10,
            AttackRange = 1,
            FireRate = 1,
            SpawnCost = 1
        }).ToArray();
        var map = new BattleMap(64, 64);
        var tree = new MapStructure
        {
            Id = "pine",
            Name = "Pine Tree",
            X = 10,
            Y = 10,
            MaxHitPoints = 1,
            HitPoints = 1
        };
        var fence = new MapStructure
        {
            Id = "fence",
            Name = "Picket Fence",
            X = 11,
            Y = 10,
            Width = 3,
            MaxHitPoints = 1,
            HitPoints = 1
        };
        map.Structures.Add(tree);
        map.Structures.Add(fence);

        var battle = new BattleSimulator(map, [allied, pact], definitions, seed: 3);
        foreach (var unit in battle.Units)
        {
            unit.X = unit.Faction == Faction.Allied ? 4 : 60;
            unit.Y = unit.Faction == Faction.Allied ? 4 : 60;
        }

        var armor = battle.Units.First(unit => unit.Faction == Faction.Allied);
        armor.X = 10.5f;
        armor.Y = 10.5f;
        armor.IsBaseDefender = false;

        battle.Update(0.1f);

        Assert.True(tree.IsDestroyed);
        Assert.True(fence.IsDestroyed);
        Assert.True(map[10, 10].IsBurning);
    }

    private static BattleTestSetup CreateBattleWithCommandCenters(
        bool clearSpawnedUnits = true,
        int currentPower = 1)
    {
        var allied = new Country
        {
            Id = "ALLY",
            Name = "Allied",
            Faction = Faction.Allied,
            BasePower = currentPower,
            CurrentPower = currentPower,
            Doctrine = "Test",
            SignatureTrait = "Test"
        };
        var pact = new Country
        {
            Id = "PACT",
            Name = "Pact",
            Faction = Faction.Pact,
            BasePower = currentPower,
            CurrentPower = currentPower,
            Doctrine = "Test",
            SignatureTrait = "Test"
        };
        var alliedUnit = MakeUnitDefinition("ally_unit", allied.Id);
        var pactUnit = MakeUnitDefinition("pact_unit", pact.Id);
        var alliedCommandCenter = MakeCommandCenter("ally_command", Faction.Allied, 2, 2);
        var pactCommandCenter = MakeCommandCenter("pact_command", Faction.Pact, 56, 56);
        var map = new BattleMap(64, 64);
        map.Structures.Add(alliedCommandCenter);
        map.Structures.Add(pactCommandCenter);
        var battle = new BattleSimulator(
            map,
            [allied, pact],
            [alliedUnit, pactUnit],
            seed: 1);
        if (clearSpawnedUnits)
        {
            battle.Units.Clear();
        }

        return new BattleTestSetup(
            battle,
            alliedUnit,
            pactUnit,
            alliedCommandCenter,
            pactCommandCenter);
    }

    private static UnitDefinition MakeUnitDefinition(string id, string countryId) => new()
    {
        Id = id,
        Name = id,
        CountryId = countryId,
        Role = UnitRole.Infantry,
        TargetType = UnitTargetType.Both,
        HitPoints = 1000,
        MoveSpeed = 4,
        AttackDamage = 100,
        AttackRange = 8,
        FireRate = 0.1f,
        SpawnCost = 1
    };

    private static SimUnit CreateTestUnit(
        int id,
        UnitDefinition definition,
        Faction faction,
        float x,
        float y,
        bool isDecoy = false) => new()
    {
        Id = id,
        Definition = definition,
        Faction = faction,
        X = x,
        Y = y,
        HitPoints = definition.HitPoints,
        MaxHitPoints = definition.HitPoints,
        BattleGroup = 0,
        IsDecoy = isDecoy
    };

    private static MapStructure MakeCommandCenter(
        string id,
        Faction faction,
        int x,
        int y) => new()
    {
        Id = id,
        Name = $"{faction} Command Center",
        X = x,
        Y = y,
        Width = 5,
        Height = 5,
        MaxHitPoints = 5000,
        HitPoints = 5000,
        Faction = faction,
        IsMilitaryTarget = true,
        IsCommandCenter = true
    };

    private static float DistanceToCenter(SimUnit unit, MapStructure structure)
    {
        var dx = unit.X - (structure.X + structure.Width * 0.5f);
        var dy = unit.Y - (structure.Y + structure.Height * 0.5f);
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    private sealed record BattleTestSetup(
        BattleSimulator Battle,
        UnitDefinition AlliedUnit,
        UnitDefinition PactUnit,
        MapStructure AlliedCommandCenter,
        MapStructure PactCommandCenter);
}
