using WarSimBettor.Core.MapGen;
using WarSimBettor.Core.Models;

namespace WarSimBettor.Core.Simulation;

public enum BattleStatus
{
    Running,
    AlliedVictory,
    PactVictory
}

public sealed class BattleSimulator
{
    private const float BaseDefenderRatio = 0.02f;
    private const int MaximumBaseDefenders = 4;
    private readonly Random _random;
    private readonly IReadOnlyList<Country> _allCountries;
    private readonly Dictionary<string, string> _countryTraits;
    private readonly Dictionary<(int X, int Y), List<MapStructure>> _structuresByAnchor = [];
    private readonly MapStructure? _alliedCommandCenter;
    private readonly MapStructure? _pactCommandCenter;
    private readonly SpatialGrid _grid = new(16);
    private readonly PooledProjectile[] _projectiles = new PooledProjectile[2048];
    private readonly bool[] _liveWagerOpened = [false, false, false];
    private int _initialUnitCount;
    private int _nextUnitId;

    public BattleMap Map { get; }
    public IReadOnlyList<Country> Countries { get; }
    public IReadOnlyList<UnitDefinition> UnitDefinitions { get; }
    public Dictionary<string, float> PowerRollModifiers { get; } = [];
    public List<SimUnit> Units { get; } = [];
    public BattleAnalytics Analytics { get; } = new();
    public BattleStatus Status { get; private set; } = BattleStatus.Running;
    public float ElapsedSeconds { get; private set; }
    public float Progress { get; private set; }
    public int PendingLiveWagerWindow { get; private set; } = -1;

    public BattleSimulator(
        BattleMap map,
        IReadOnlyList<Country> countries,
        IReadOnlyList<UnitDefinition> unitDefinitions,
        int? seed = null,
        IReadOnlyList<Country>? allCountries = null)
    {
        Map = map;
        _alliedCommandCenter = map.Structures.FirstOrDefault(
            structure => structure.IsCommandCenter && structure.Faction == Faction.Allied);
        _pactCommandCenter = map.Structures.FirstOrDefault(
            structure => structure.IsCommandCenter && structure.Faction == Faction.Pact);
        Countries = countries;
        _allCountries = allCountries ?? countries;
        _countryTraits = _allCountries.ToDictionary(country => country.Id, country => country.SignatureTrait);
        foreach (var structure in map.Structures)
        {
            var anchor = (structure.X, structure.Y);
            if (!_structuresByAnchor.TryGetValue(anchor, out var anchoredStructures))
            {
                anchoredStructures = [];
                _structuresByAnchor.Add(anchor, anchoredStructures);
            }

            anchoredStructures.Add(structure);
        }
        UnitDefinitions = unitDefinitions;
        _random = new Random(seed ?? Environment.TickCount);
        SpawnForces();
        _initialUnitCount = Units.Count;
    }

    public IReadOnlyList<PooledProjectile> Projectiles => _projectiles;

    private void SpawnForces()
    {
        foreach (var country in Countries)
        {
            var allied = country.Faction == Faction.Allied;
            var countryDefs = UnitDefinitions
                .Where(definition => definition.CountryId == country.Id)
                .ToArray();

            if (countryDefs.Length == 0)
            {
                throw new InvalidOperationException($"No unit roster is defined for {country.Id}.");
            }

            var modifier = 1.0f + (float)(_random.NextDouble() * 0.5d - 0.25d);
            PowerRollModifiers[country.Id] = modifier - 1.0f;
            var effectivePower = country.CurrentPower * modifier;
            var budget = (int)(effectivePower * 10.0f);
            var exchangeCandidates = _allCountries
                .Where(candidate => candidate.Faction == country.Faction && candidate.Id != country.Id)
                .Select(candidate => new
                {
                    Definitions = UnitDefinitions
                        .Where(definition => definition.CountryId == candidate.Id)
                        .ToArray()
                })
                .Where(candidate => candidate.Definitions.Length > 0)
                .ToArray();
            var exchangeCountry = exchangeCandidates.Length == 0
                ? null
                : exchangeCandidates[_random.Next(exchangeCandidates.Length)];
            var exchangeBudget = exchangeCountry is null ? 0 : (int)(budget * 0.12f);
            var mainBudget = budget - exchangeBudget;
            var originX = allied ? 20 : Map.Width - 20;
            var originY = allied ? 20 : Map.Height - 20;
            var sideSpawnCount = 0;
            var groupOffset = allied ? 0 : 12;

            SpawnSide(country, countryDefs, mainBudget, originX, originY, groupOffset, ref sideSpawnCount);
            if (exchangeCountry is not null)
            {
                SpawnSide(
                    country,
                    exchangeCountry.Definitions,
                    exchangeBudget,
                    originX,
                    originY,
                    groupOffset + 6,
                    ref sideSpawnCount);
            }

        }
        AssignBaseDefenders(Faction.Allied);
        AssignBaseDefenders(Faction.Pact);
    }

    private void AssignBaseDefenders(Faction faction)
    {
        var groundUnits = Units
            .Where(unit => unit.Faction == faction && !IsAirUnit(unit))
            .ToArray();
        if (groundUnits.Length == 0)
        {
            return;
        }

        var defenderCount = Math.Clamp(
            (int)MathF.Ceiling(groundUnits.Length * BaseDefenderRatio),
            1,
            MaximumBaseDefenders);
        var infantry = groundUnits
            .Where(unit => unit.Definition.Role == UnitRole.Infantry)
            .ToArray();
        var defenderCandidates = infantry.Length > 0 ? infantry : groundUnits;
        var commandCenter = faction == Faction.Allied
            ? _alliedCommandCenter
            : _pactCommandCenter;
        var baseX = commandCenter is null
            ? faction == Faction.Allied ? 20 : Map.Width - 20
            : commandCenter.X + commandCenter.Width * 0.5f;
        var baseY = commandCenter is null
            ? faction == Faction.Allied ? 20 : Map.Height - 20
            : commandCenter.Y + commandCenter.Height * 0.5f;

        foreach (var defender in defenderCandidates
                     .OrderBy(unit => DistanceSquared(unit.X, unit.Y, baseX, baseY))
                     .Take(defenderCount))
        {
            defender.IsBaseDefender = true;
        }
    }

    private void SpawnSide(
        Country country,
        UnitDefinition[] defs,
        int budget,
        float originX,
        float originY,
        int groupOffset,
        ref int sideSpawnCount)
    {
        while (budget > 0 && sideSpawnCount < 400)
        {
            var group = groupOffset + sideSpawnCount % 6;
            var groupRole = (group % 6) switch
            {
                0 => UnitRole.Armor,
                1 or 2 => UnitRole.Infantry,
                3 => UnitRole.Artillery,
                4 => UnitRole.AntiAir,
                _ => UnitRole.AirSuperiority
            };
            var groupRoster = defs.Where(definition =>
                definition.Role == groupRole ||
                groupRole == UnitRole.AirSuperiority &&
                definition.Role is UnitRole.AirSuperiority or UnitRole.Strike or UnitRole.Gunship or UnitRole.Bomber or UnitRole.Drone)
                .ToArray();
            if (groupRoster.Length == 0)
            {
                groupRoster = defs;
            }

            var affordable = groupRoster
                .Where(definition => GetBudgetSpawnCost(definition) <= budget)
                .ToArray();
            if (affordable.Length == 0)
            {
                affordable = groupRoster;
            }

            var definition = affordable[_random.Next(affordable.Length)];
            budget -= GetBudgetSpawnCost(definition);

            var angle = _random.NextDouble() * Math.PI * 2.0d;
            var radius = _random.NextDouble() * 18.0d;
            var x = (float)Math.Clamp(originX + Math.Cos(angle) * radius, 2, Map.Width - 3);
            var y = (float)Math.Clamp(originY + Math.Sin(angle) * radius, 2, Map.Height - 3);

            Units.Add(new SimUnit
            {
                Id = _nextUnitId++,
                Definition = definition,
                Faction = country.Faction,
                X = x,
                Y = y,
                HitPoints = definition.HitPoints,
                MaxHitPoints = definition.HitPoints,
                BattleGroup = group
            });
            sideSpawnCount++;
        }
    }

    public void Update(float deltaSeconds)
    {
        if (Status != BattleStatus.Running)
        {
            return;
        }

        ElapsedSeconds += deltaSeconds;
        var activeCombatUnits = Units.Count(unit => !unit.IsDestroyed && !unit.IsDecoy);
        Progress = _initialUnitCount == 0
            ? 1.0f
            : Math.Clamp(1.0f - (float)activeCombatUnits / _initialUnitCount, 0.0f, 1.0f);

        var thresholds = new[] { 0.25f, 0.50f, 0.75f };
        for (var i = 0; i < thresholds.Length; i++)
        {
            if (!_liveWagerOpened[i] && Progress >= thresholds[i])
            {
                _liveWagerOpened[i] = true;
                PendingLiveWagerWindow = i + 1;
            }
        }

        for (var i = 0; i < _projectiles.Length; i++)
        {
            if (!_projectiles[i].Active)
            {
                continue;
            }

            _projectiles[i].TimeRemaining -= deltaSeconds;
            if (_projectiles[i].TimeRemaining <= 0)
            {
                _projectiles[i].Active = false;
            }
        }

        _grid.Rebuild(Units);
        foreach (var unit in Units)
        {
            if (unit.IsDestroyed)
            {
                continue;
            }

            UpdateUnitEffects(unit, deltaSeconds);
            if (unit.IsDecoy || unit.DisabledRemaining > 0)
            {
                continue;
            }

            unit.Cooldown -= deltaSeconds;
            SimUnit? target = null;
            var nearestDistance = float.MaxValue;

            foreach (var index in _grid.Query(unit, GetAttackRange(unit)))
            {
                var candidate = Units[index];
                if (candidate.IsDestroyed ||
                    candidate.Faction == unit.Faction ||
                    !CanTarget(unit, candidate))
                {
                    continue;
                }

                var dx = candidate.X - unit.X;
                var dy = candidate.Y - unit.Y;
                var distance = MathF.Sqrt(dx * dx + dy * dy);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    target = candidate;
                }
            }

            if (target is not null)
            {
                unit.FacingRadians = MathF.Atan2(target.Y - unit.Y, target.X - unit.X);
                if (unit.Cooldown <= 0)
                {
                    ApplyDamage(unit, target);
                    unit.Cooldown = GetCooldownDuration(unit);
                }
            }

            if (!unit.IsBaseDefender)
            {
                MoveTowardEnemyBase(unit, deltaSeconds, preserveFacing: target is not null);
            }
        }

        Units.RemoveAll(unit => unit.IsDestroyed);
        UpdateGroundControl();
        EvaluateStructures();
        EvaluateDefensiveStructures(deltaSeconds);
        RepairFriendlyUnits(deltaSeconds);
        EvaluateVictory();
    }

    public int ConsumeLiveWagerWindow()
    {
        var window = PendingLiveWagerWindow;
        PendingLiveWagerWindow = -1;
        return window;
    }

    public BattleAnalyticsSnapshot GetAnalyticsSnapshot()
    {
        var alliedUnits = Units.Where(unit =>
            !unit.IsDestroyed && !unit.IsDecoy && unit.Faction == Faction.Allied).ToArray();
        var pactUnits = Units.Where(unit =>
            !unit.IsDestroyed && !unit.IsDecoy && unit.Faction == Faction.Pact).ToArray();

        return new BattleAnalyticsSnapshot(
            ElapsedSeconds,
            alliedUnits.Length,
            pactUnits.Length,
            Analytics.AlliedKills,
            Analytics.PactKills,
            Analytics.AlliedLosses,
            Analytics.PactLosses,
            Analytics.AlliedUnitCostLost,
            Analytics.PactUnitCostLost,
            CalculateRemainingValue(alliedUnits),
            CalculateRemainingValue(pactUnits),
            Analytics.AlliedDistanceTravelled,
            Analytics.PactDistanceTravelled,
            Analytics.AlliedGroundCellsHeld,
            Analytics.PactGroundCellsHeld,
            Analytics.ContestedGroundCells,
            Analytics.AlliedStructuresDestroyed,
            Analytics.PactStructuresDestroyed);
    }

    private static int CalculateRemainingValue(IEnumerable<SimUnit> units)
    {
        return units.Sum(unit => unit.MaxHitPoints <= 0
            ? 0
            : (int)(unit.Definition.SpawnCost * (unit.HitPoints / (float)unit.MaxHitPoints)));
    }

    private void UpdateGroundControl()
    {
        const byte alliedBit = 1;
        const byte pactBit = 2;
        var occupancy = new Dictionary<(int X, int Y), byte>();
        foreach (var unit in Units)
        {
            if (unit.IsDestroyed ||
                unit.IsDecoy ||
                unit.Definition.Role is UnitRole.AirSuperiority or UnitRole.Bomber or UnitRole.Gunship or UnitRole.Drone)
            {
                continue;
            }

            var cell = (
                (int)(unit.X / _grid.CellSize),
                (int)(unit.Y / _grid.CellSize));
            occupancy.TryGetValue(cell, out var factionBits);
            occupancy[cell] = (byte)(factionBits | (unit.Faction == Faction.Allied ? alliedBit : pactBit));
        }

        Analytics.AlliedGroundCellsHeld = occupancy.Count(entry => entry.Value == alliedBit);
        Analytics.PactGroundCellsHeld = occupancy.Count(entry => entry.Value == pactBit);
        Analytics.ContestedGroundCells = occupancy.Count(entry => entry.Value == (alliedBit | pactBit));
    }

    public bool ApplyIntervention(
        string interventionId,
        Faction backedFaction,
        float targetX,
        float targetY)
    {
        var friendlyUnits = Units.Where(unit => unit.Faction == backedFaction && !unit.IsDestroyed).ToArray();
        var enemyUnits = Units.Where(unit => unit.Faction != backedFaction && !unit.IsDestroyed).ToArray();
        var radiusSquared = 24 * 24;

        switch (interventionId)
        {
            case "operation_fortitude":
            {
                var definition = UnitDefinitions.FirstOrDefault(unit => unit.Role == UnitRole.Armor);
                if (definition is null)
                {
                    return false;
                }

                for (var i = 0; i < 10; i++)
                {
                    var offset = i - 5;
                    Units.Add(new SimUnit
                    {
                        Id = _nextUnitId++,
                        Definition = definition,
                        Faction = backedFaction,
                        X = Math.Clamp(targetX + offset, 0, Map.Width - 1),
                        Y = Math.Clamp(targetY + (i % 2 == 0 ? 2 : -2), 0, Map.Height - 1),
                        HitPoints = 1,
                        MaxHitPoints = 1,
                        IsDecoy = true,
                        RemainingLifetime = 15,
                        BattleGroup = -1
                    });
                }

                return true;
            }
            case "enigma_intercept":
                foreach (var unit in friendlyUnits)
                {
                    unit.DamageMultiplier = 1.10f;
                    unit.DamageBuffRemaining = 15;
                }
                return true;
            case "rasputitsa":
            {
                var affected = enemyUnits.Where(unit =>
                    (unit.Definition.Role is not UnitRole.AirSuperiority and not UnitRole.Bomber and not UnitRole.Gunship) &&
                    DistanceSquared(unit.X, unit.Y, targetX, targetY) <= radiusSquared).ToArray();
                foreach (var unit in affected)
                {
                    unit.MoveSpeedMultiplier = 0.55f;
                    unit.SlowRemaining = 20;
                }
                return affected.Length > 0;
            }
            case "berlin_airlift":
            {
                var healed = false;
                foreach (var unit in friendlyUnits)
                {
                    if (DistanceSquared(unit.X, unit.Y, targetX, targetY) > radiusSquared)
                    {
                        continue;
                    }

                    unit.HitPoints = Math.Min(unit.MaxHitPoints, unit.HitPoints + (int)(unit.MaxHitPoints * 0.15f));
                    healed = true;
                }
                return healed;
            }
            case "doolittle_morale_strike":
            {
                var targetStructures = Map.Structures.Where(structure =>
                    !structure.IsDestroyed &&
                    structure.Faction != backedFaction &&
                    structure.Faction is not null &&
                    DistanceSquared(
                        structure.X + structure.Width * 0.5f,
                        structure.Y + structure.Height * 0.5f,
                        targetX,
                        targetY) <= radiusSquared).ToArray();
                foreach (var structure in targetStructures)
                {
                    if (structure.ApplyDamage(500))
                    {
                        if (structure.Faction == Faction.Allied)
                        {
                            Analytics.PactStructuresDestroyed++;
                        }
                        else
                        {
                            Analytics.AlliedStructuresDestroyed++;
                        }
                    }
                }
                foreach (var unit in friendlyUnits)
                {
                    unit.AttackRateMultiplier = 1.10f;
                    unit.AttackRateBuffRemaining = 10;
                }
                return true;
            }
            case "operation_bodyguard":
            {
                var affected = enemyUnits.Where(unit =>
                    DistanceSquared(unit.X, unit.Y, targetX, targetY) <= radiusSquared).ToArray();
                foreach (var unit in affected)
                {
                    unit.IncomingDamageMultiplier = 0.65f;
                    unit.IncomingDamageDebuffRemaining = 12;
                }
                return affected.Length > 0;
            }
            case "scorched_earth":
            {
                var centerX = (int)targetX;
                var centerY = (int)targetY;
                var radius = 4;
                for (var y = centerY - radius; y <= centerY + radius; y++)
                {
                    for (var x = centerX - radius; x <= centerX + radius; x++)
                    {
                        if (Map.Contains(x, y) && DistanceSquared(x, y, targetX, targetY) <= radius * radius)
                        {
                            Map.ApplyTileDamage(x, y, int.MaxValue);
                        }
                    }
                }
                return Map.Contains(centerX, centerY);
            }
            case "operation_mincemeat":
            {
                foreach (var unit in enemyUnits.Where(unit =>
                             DistanceSquared(unit.X, unit.Y, targetX, targetY) <= radiusSquared))
                {
                    unit.DiversionX = targetX;
                    unit.DiversionY = targetY;
                    unit.DiversionRemaining = 15;
                }
                return true;
            }
            case "window_chaff":
            {
                var affected = enemyUnits.Where(unit =>
                    unit.Definition.Role == UnitRole.AntiAir &&
                    DistanceSquared(unit.X, unit.Y, targetX, targetY) <= radiusSquared).ToArray();
                foreach (var unit in affected)
                {
                    unit.DisabledRemaining = 12;
                }
                return affected.Length > 0;
            }
            case "navajo_code_talkers":
                foreach (var unit in friendlyUnits)
                {
                    unit.AttackRateMultiplier = 1.25f;
                    unit.AttackRateBuffRemaining = 20;
                }
                return friendlyUnits.Length > 0;
            default:
                return false;
        }
    }

    private static void UpdateUnitEffects(SimUnit unit, float deltaSeconds)
    {
        unit.MuzzleFlashRemaining = Math.Max(0, unit.MuzzleFlashRemaining - deltaSeconds);
        if (unit.RemainingLifetime > 0)
        {
            unit.RemainingLifetime -= deltaSeconds;
            if (unit.RemainingLifetime <= 0)
            {
                unit.HitPoints = 0;
            }
        }

        if (unit.DamageBuffRemaining > 0 && (unit.DamageBuffRemaining -= deltaSeconds) <= 0)
        {
            unit.DamageMultiplier = 1.0f;
        }

        if (unit.SlowRemaining > 0 && (unit.SlowRemaining -= deltaSeconds) <= 0)
        {
            unit.MoveSpeedMultiplier = 1.0f;
        }

        if (unit.AttackRateBuffRemaining > 0 && (unit.AttackRateBuffRemaining -= deltaSeconds) <= 0)
        {
            unit.AttackRateMultiplier = 1.0f;
        }

        if (unit.IncomingDamageDebuffRemaining > 0 &&
            (unit.IncomingDamageDebuffRemaining -= deltaSeconds) <= 0)
        {
            unit.IncomingDamageMultiplier = 1.0f;
        }

        if (unit.DisabledRemaining > 0)
        {
            unit.DisabledRemaining -= deltaSeconds;
        }

        if (unit.DiversionRemaining > 0)
        {
            unit.DiversionRemaining -= deltaSeconds;
            if (unit.DiversionRemaining <= 0)
            {
                unit.DiversionX = null;
                unit.DiversionY = null;
            }
        }
    }

    private static float DistanceSquared(float x1, float y1, float x2, float y2)
    {
        var dx = x1 - x2;
        var dy = y1 - y2;
        return dx * dx + dy * dy;
    }

    private void ApplyDamage(SimUnit attacker, SimUnit target)
    {
        var veterancyBonus = attacker.KillCount >= 8 ? 1.15f : attacker.KillCount >= 3 ? 1.08f : 1.0f;
        var targetArmor = (float)target.Definition.Armor;
        if (HasTrait(attacker, "Krupp Steel") && target.Definition.Role == UnitRole.Armor)
        {
            targetArmor *= 0.8f;
        }

        if (HasTrait(target, "Stiff Upper Lip") && IsWithinHomeSector(target))
        {
            targetArmor *= 1.15f;
        }

        var antiAirProtection = HasAntiAirProtection(target) ? 0.8f : 1.0f;
        var damage = Math.Max(
            1,
            (int)((attacker.Definition.AttackDamage - targetArmor * 0.25f) *
                  veterancyBonus *
                  attacker.DamageMultiplier *
                  target.IncomingDamageMultiplier *
                  antiAirProtection));
        target.HitPoints -= damage;
        attacker.MuzzleFlashRemaining = 0.09f;
        AcquireProjectile(attacker.X, attacker.Y, target.X, target.Y);
        DamageNearbyEnvironment(attacker, target.X, target.Y, target);

        if (target.IsDestroyed)
        {
            attacker.RecordKill();
            Analytics.RecordUnitDestroyed(target, attacker.Faction);
        }
    }

    private static float VeterancyAttackRateMultiplier(SimUnit unit) =>
        unit.VeterancyLevel >= 2 ? 1.10f : unit.VeterancyLevel == 1 ? 1.05f : 1.0f;

    private static bool CanTarget(SimUnit attacker, SimUnit target)
    {
        var targetIsAir = target.Definition.Role is
            UnitRole.AirSuperiority or UnitRole.Bomber or UnitRole.Gunship or UnitRole.Drone;
        return attacker.Definition.TargetType switch
        {
            UnitTargetType.Ground => !targetIsAir,
            UnitTargetType.Air => targetIsAir,
            _ => true
        };
    }

    private void DamageNearbyEnvironment(
        SimUnit attacker,
        float impactX,
        float impactY,
        SimUnit? directTarget = null)
    {
        var splashMultiplier = HasTrait(attacker, "Artillery Doctrine") &&
                               attacker.Definition.Role == UnitRole.Artillery
            ? 1.25f
            : HasTrait(attacker, "Massed Barrage") &&
              attacker.Definition.Role == UnitRole.Artillery
                ? 1.5f
                : 1.0f;
        var splashRadius = Math.Max(0.75f, attacker.Definition.SplashRadius * splashMultiplier);
        var splashDamage = Math.Max(1, attacker.Definition.AttackDamage / 4);
        var pendingExplosions = new Queue<(float X, float Y, float Radius, int Damage, SimUnit? ExcludedUnit)>();
        var detonatedStructures = new HashSet<string>();
        pendingExplosions.Enqueue((impactX, impactY, splashRadius, splashDamage, directTarget));

        while (pendingExplosions.Count > 0 && detonatedStructures.Count < 12)
        {
            var explosion = pendingExplosions.Dequeue();
            var radiusSquared = explosion.Radius * explosion.Radius;
            foreach (var structure in Map.Structures)
            {
                if (structure.IsDestroyed || structure.IsMilitaryTarget || structure.Faction is not null)
                {
                    continue;
                }

                var nearestX = Math.Clamp(explosion.X, structure.X, structure.X + structure.Width);
                var nearestY = Math.Clamp(explosion.Y, structure.Y, structure.Y + structure.Height);
                if (DistanceSquared(nearestX, nearestY, explosion.X, explosion.Y) > radiusSquared)
                {
                    continue;
                }

                if (structure.ApplyDamage(explosion.Damage) &&
                    structure.IsExplosive &&
                    detonatedStructures.Add(structure.Id))
                {
                    pendingExplosions.Enqueue((
                        structure.X + structure.Width * 0.5f,
                        structure.Y + structure.Height * 0.5f,
                        Math.Max(3, splashRadius),
                        200,
                        null));
                }
            }

            foreach (var unit in Units)
            {
                if (unit.IsDestroyed ||
                    unit == explosion.ExcludedUnit ||
                    DistanceSquared(unit.X, unit.Y, explosion.X, explosion.Y) > radiusSquared)
                {
                    continue;
                }

                unit.HitPoints -= Math.Max(1, (int)(explosion.Damage - unit.Definition.Armor * 0.15f));
                if (unit.IsDestroyed)
                {
                    attacker.RecordKill();
                    Analytics.RecordUnitDestroyed(unit, attacker.Faction);
                }
            }

            var tileRadius = (int)MathF.Ceiling(explosion.Radius);
            for (var y = (int)explosion.Y - tileRadius; y <= explosion.Y + tileRadius; y++)
            {
                for (var x = (int)explosion.X - tileRadius; x <= explosion.X + tileRadius; x++)
                {
                    if (!Map.Contains(x, y) ||
                        DistanceSquared(x, y, explosion.X, explosion.Y) > radiusSquared)
                    {
                        continue;
                    }

                    Map.ApplyTileDamage(x, y, explosion.Damage);
                    if (explosion.Damage >= 100)
                    {
                        Map[x, y].IsBurning = true;
                    }
                }
            }
        }
    }

    private void DamageOverrunProps(SimUnit unit, float x, float y, float deltaSeconds)
    {
        if (unit.Definition.Role is not UnitRole.Armor and not UnitRole.Recon)
        {
            return;
        }

        var tileX = (int)x;
        var tileY = (int)y;
        var damage = Math.Max(1, (int)MathF.Ceiling(unit.Definition.MoveSpeed * deltaSeconds * 70));
        for (var anchorY = tileY - 2; anchorY <= tileY + 2; anchorY++)
        {
            for (var anchorX = tileX - 2; anchorX <= tileX + 2; anchorX++)
            {
                if (!_structuresByAnchor.TryGetValue((anchorX, anchorY), out var structures))
                {
                    continue;
                }

                foreach (var structure in structures)
                {
                    if (structure.IsDestroyed ||
                        structure.Faction is not null ||
                        !IsCrushableProp(structure.Name))
                    {
                        continue;
                    }

                    var nearestX = Math.Clamp(x, structure.X, structure.X + structure.Width);
                    var nearestY = Math.Clamp(y, structure.Y, structure.Y + structure.Height);
                    if (DistanceSquared(x, y, nearestX, nearestY) > 0.5f * 0.5f)
                    {
                        continue;
                    }

                    if (structure.ApplyDamage(damage) &&
                        structure.IsExplosive)
                    {
                        DamageNearbyEnvironment(
                            unit,
                            structure.X + structure.Width * 0.5f,
                            structure.Y + structure.Height * 0.5f);
                    }

                    if (structure.Name.Contains("Tree", StringComparison.OrdinalIgnoreCase) &&
                        Map.Contains(structure.X, structure.Y))
                    {
                        Map[structure.X, structure.Y].IsBurning = true;
                    }
                }
            }
        }
    }

    private static bool IsCrushableProp(string name) =>
        name.Contains("Tree", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("Boulder", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("Fence", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("Sedan", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("Vehicle", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("Truck", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("Bus", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("Rover", StringComparison.OrdinalIgnoreCase);

    private void MoveTowardEnemyBase(SimUnit unit, float deltaSeconds, bool preserveFacing)
    {
        var enemyCommandCenter = unit.Faction == Faction.Allied
            ? _pactCommandCenter
            : _alliedCommandCenter;
        var baseTargetX = enemyCommandCenter is null
            ? unit.Faction == Faction.Allied ? Map.Width - 20 : 20
            : enemyCommandCenter.X + enemyCommandCenter.Width * 0.5f;
        var baseTargetY = enemyCommandCenter is null
            ? unit.Faction == Faction.Allied ? Map.Height - 20 : 20
            : enemyCommandCenter.Y + enemyCommandCenter.Height * 0.5f;
        var targetX = unit.DiversionX ?? baseTargetX;
        var targetY = unit.DiversionY ?? baseTargetY;
        var approachX = Map.Width * (unit.Faction == Faction.Allied ? 0.78f : 0.22f);
        var lane = Math.Abs(unit.BattleGroup % 6);
        if (unit.Faction == Faction.Pact)
        {
            lane = 5 - lane;
        }

        var approachY = Map.Height * (lane + 0.5f) / 6;
        var isAtEnemySide = unit.Faction == Faction.Allied
            ? unit.X >= approachX
            : unit.X <= approachX;
        if (unit.DiversionX is null && !isAtEnemySide)
        {
            targetX = approachX;
            targetY = approachY;
        }

        var dx = targetX - unit.X;
        var dy = targetY - unit.Y;
        var distance = MathF.Sqrt(dx * dx + dy * dy);
        if (distance < 0.01f)
        {
            return;
        }

        if (!preserveFacing)
        {
            unit.FacingRadians = MathF.Atan2(dy, dx);
        }
        var speedMultiplier = unit.MoveSpeedMultiplier;
        var tileX = (int)unit.X;
        var tileY = (int)unit.Y;
        if (Map.Contains(tileX, tileY) &&
            Map[tileX, tileY].IsRoad &&
            HasTrait(unit, "Rapid Maneuver"))
        {
            speedMultiplier *= 1.2f;
        }

        if (Map.Contains(tileX, tileY) &&
            Map[tileX, tileY].IsCratered &&
            !HasTrait(unit, "Peacekeeper Grit"))
        {
            speedMultiplier *= 0.70f;
        }

        var speed = unit.Definition.MoveSpeed * speedMultiplier * deltaSeconds;
        var previousX = unit.X;
        var previousY = unit.Y;
        var nextX = (float)Math.Clamp(unit.X + dx / distance * speed, 0, Map.Width - 1);
        var nextY = (float)Math.Clamp(unit.Y + dy / distance * speed, 0, Map.Height - 1);
        DamageOverrunProps(unit, nextX, nextY, deltaSeconds);
        unit.X = nextX;
        unit.Y = nextY;
        var distanceMoved = MathF.Sqrt(
            MathF.Pow(unit.X - previousX, 2) +
            MathF.Pow(unit.Y - previousY, 2));
        unit.DistanceTravelled += distanceMoved;
        Analytics.RecordDistance(unit.Faction, distanceMoved);
    }

    private void EvaluateStructures()
    {
        foreach (var unit in Units)
        {
            if (unit.IsDestroyed ||
                unit.Cooldown > 0 ||
                unit.Definition.TargetType == UnitTargetType.Air)
            {
                continue;
            }

            MapStructure? target = null;
            var nearestDistance = GetAttackRange(unit);
            foreach (var structure in Map.Structures)
            {
                if (structure.IsDestroyed ||
                    structure.Faction == unit.Faction ||
                    structure.Faction is null)
                {
                    continue;
                }

                var dx = (structure.X + structure.Width * 0.5f) - unit.X;
                var dy = (structure.Y + structure.Height * 0.5f) - unit.Y;
                var distance = MathF.Sqrt(dx * dx + dy * dy);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    target = structure;
                }
            }

            if (target is null)
            {
                continue;
            }

            var damageMultiplier = HasTrait(unit, "Shock & Awe") &&
                                   unit.Definition.Role == UnitRole.Bomber
                ? 1.3f
                : HasTrait(unit, "Asymmetric Attrition") &&
                  unit.Definition.Role == UnitRole.Drone
                    ? 1.3f
                    : 1.0f;
            var structureDamage = Math.Max(
                1,
                (int)(unit.Definition.AttackDamage * unit.DamageMultiplier * damageMultiplier));
            if (target.ApplyDamage(structureDamage))
            {
                if (target.Faction == Faction.Allied)
                {
                    Analytics.PactStructuresDestroyed++;
                }
                else
                {
                    Analytics.AlliedStructuresDestroyed++;
                }

                if (target.IsCommandCenter && target.Faction is Faction destroyedFaction)
                {
                    Status = destroyedFaction == Faction.Allied
                        ? BattleStatus.PactVictory
                        : BattleStatus.AlliedVictory;
                    return;
                }
            }

            AcquireProjectile(unit.X, unit.Y,
                target.X + target.Width * 0.5f,
                target.Y + target.Height * 0.5f);
            unit.MuzzleFlashRemaining = 0.09f;
            DamageNearbyEnvironment(
                unit,
                target.X + target.Width * 0.5f,
                target.Y + target.Height * 0.5f);
            unit.Cooldown = GetCooldownDuration(unit);
        }
    }

    private void EvaluateDefensiveStructures(float deltaSeconds)
    {
        foreach (var structure in Map.Structures)
        {
            if (structure.IsDestroyed ||
                !structure.IsMilitaryTarget ||
                structure.Faction is null ||
                (!structure.Name.Contains("SAM", StringComparison.OrdinalIgnoreCase) &&
                 !structure.Name.Contains("Pillbox", StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            structure.Cooldown -= deltaSeconds;
            if (structure.Cooldown > 0)
            {
                continue;
            }

            var targetsAir = structure.Name.Contains("SAM", StringComparison.OrdinalIgnoreCase);
            var attackRange = targetsAir ? 20 : 8;
            SimUnit? target = null;
            var nearestDistance = (float)attackRange;
            foreach (var unit in Units)
            {
                if (unit.IsDestroyed ||
                    unit.Faction == structure.Faction ||
                    IsAirUnit(unit) != targetsAir)
                {
                    continue;
                }

                var distance = MathF.Sqrt(DistanceSquared(
                    unit.X,
                    unit.Y,
                    structure.X + structure.Width * 0.5f,
                    structure.Y + structure.Height * 0.5f));
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    target = unit;
                }
            }

            if (target is null)
            {
                continue;
            }

            var damage = targetsAir ? 65 : 35;
            target.HitPoints -= Math.Max(1, damage - target.Definition.Armor / 5);
            AcquireProjectile(
                structure.X + structure.Width * 0.5f,
                structure.Y + structure.Height * 0.5f,
                target.X,
                target.Y);
            if (target.IsDestroyed)
            {
                Analytics.RecordUnitDestroyed(target, structure.Faction.Value);
            }

            structure.Cooldown = targetsAir ? 1.2f : 1.6f;
        }
    }

    private void RepairFriendlyUnits(float deltaSeconds)
    {
        foreach (var structure in Map.Structures)
        {
            if (structure.IsDestroyed || structure.Faction is null)
            {
                continue;
            }

            var repairsGround = structure.Name.Contains("War Factory", StringComparison.OrdinalIgnoreCase) ||
                                structure.Name.Contains("Barracks", StringComparison.OrdinalIgnoreCase);
            var repairsAir = structure.Name.Contains("Airfield", StringComparison.OrdinalIgnoreCase);
            if (!repairsGround && !repairsAir)
            {
                continue;
            }

            foreach (var unit in Units)
            {
                if (unit.IsDestroyed ||
                    unit.Faction != structure.Faction ||
                    (repairsAir != IsAirUnit(unit)) ||
                    DistanceSquared(
                        unit.X,
                        unit.Y,
                        structure.X + structure.Width * 0.5f,
                        structure.Y + structure.Height * 0.5f) > 64)
                {
                    continue;
                }

                var repair = Math.Max(1, (int)MathF.Ceiling(deltaSeconds * (repairsAir ? 5 : 3)));
                unit.HitPoints = Math.Min(unit.MaxHitPoints, unit.HitPoints + repair);
            }
        }
    }

    private static bool IsAirUnit(SimUnit unit) =>
        unit.Definition.Role is UnitRole.AirSuperiority or
            UnitRole.Bomber or
            UnitRole.Gunship or
            UnitRole.Drone;

    private int GetBudgetSpawnCost(UnitDefinition definition) =>
        HasTrait(definition.CountryId, "Swarm Logistics") && definition.Role == UnitRole.Infantry
            ? Math.Max(1, (int)(definition.SpawnCost * 0.8f))
            : definition.SpawnCost;

    private float GetAttackRange(SimUnit unit) =>
        unit.Definition.AttackRange *
        (HasTrait(unit, "Artillery Doctrine") && unit.Definition.Role == UnitRole.Artillery ? 1.25f : 1.0f);

    private float GetCooldownDuration(SimUnit unit)
    {
        var reloadMultiplier = HasTrait(unit, "Mecha-Precision") ? 1.15f : 1.0f;
        return unit.Definition.FireRate /
               (unit.AttackRateMultiplier * VeterancyAttackRateMultiplier(unit) * reloadMultiplier);
    }

    private bool HasAntiAirProtection(SimUnit target) =>
        HasTrait(target, "Iron Umbrella") &&
        Units.Any(unit =>
            !unit.IsDestroyed &&
            unit.Faction == target.Faction &&
            unit.Definition.Role == UnitRole.AntiAir &&
            HasTrait(unit, "Iron Umbrella") &&
            DistanceSquared(unit.X, unit.Y, target.X, target.Y) <= 64);

    private bool IsWithinHomeSector(SimUnit unit) =>
        unit.Faction == Faction.Allied
            ? unit.X <= Map.Width * 0.22f
            : unit.X >= Map.Width * 0.78f;

    private bool HasTrait(SimUnit unit, string trait) =>
        HasTrait(unit.Definition.CountryId, trait);

    private bool HasTrait(string countryId, string trait) =>
        _countryTraits.TryGetValue(countryId, out var countryTrait) &&
        string.Equals(countryTrait, trait, StringComparison.Ordinal);

    private void EvaluateVictory()
    {
        if (Status != BattleStatus.Running)
        {
            return;
        }

        var alliedCommandCenter = _alliedCommandCenter;
        var pactCommandCenter = _pactCommandCenter;

        if (alliedCommandCenter is not null && pactCommandCenter is not null)
        {
            if (alliedCommandCenter.IsDestroyed && !pactCommandCenter.IsDestroyed)
            {
                Status = BattleStatus.PactVictory;
                return;
            }

            if (pactCommandCenter.IsDestroyed && !alliedCommandCenter.IsDestroyed)
            {
                Status = BattleStatus.AlliedVictory;
                return;
            }
        }

        var alliedUnits = Units.Any(unit =>
            !unit.IsDestroyed && !unit.IsDecoy && unit.Faction == Faction.Allied);
        var pactUnits = Units.Any(unit =>
            !unit.IsDestroyed && !unit.IsDecoy && unit.Faction == Faction.Pact);
        if (alliedUnits == pactUnits)
        {
            return;
        }

        var defeatedFaction = alliedUnits ? Faction.Pact : Faction.Allied;
        var defeatedCommandCenter = defeatedFaction == Faction.Allied
            ? alliedCommandCenter
            : pactCommandCenter;
        if (defeatedCommandCenter is not null &&
            !defeatedCommandCenter.IsDestroyed &&
            defeatedCommandCenter.ApplyDamage(defeatedCommandCenter.HitPoints))
        {
            if (defeatedFaction == Faction.Allied)
            {
                Analytics.AlliedStructuresDestroyed++;
            }
            else
            {
                Analytics.PactStructuresDestroyed++;
            }
        }

        Status = alliedUnits
            ? BattleStatus.AlliedVictory
            : BattleStatus.PactVictory;
    }

    private void AcquireProjectile(float startX, float startY, float endX, float endY)
    {
        for (var i = 0; i < _projectiles.Length; i++)
        {
            if (_projectiles[i].Active)
            {
                continue;
            }

            _projectiles[i] = new PooledProjectile
            {
                Active = true,
                StartX = startX,
                StartY = startY,
                EndX = endX,
                EndY = endY,
                TimeRemaining = 0.12f
            };
            return;
        }
    }
}
