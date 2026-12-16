using WarSimBettor.Core.Models;

namespace WarSimBettor.Core.Simulation;

public sealed class SimUnit
{
    public int Id { get; init; }
    public required UnitDefinition Definition { get; init; }
    public required Faction Faction { get; init; }
    public float X { get; set; }
    public float Y { get; set; }
    public float FacingRadians { get; set; }
    public float MuzzleFlashRemaining { get; set; }
    public int HitPoints { get; set; }
    public int MaxHitPoints { get; set; }
    public int VeterancyKills { get; set; }
    public int KillCount { get; set; }
    public int VeterancyLevel => KillCount >= 8 ? 2 : KillCount >= 3 ? 1 : 0;
    public float Cooldown { get; set; }
    public int BattleGroup { get; init; }
    public bool IsBaseDefender { get; set; }
    public float DistanceTravelled { get; set; }
    public bool IsDecoy { get; init; }
    public float RemainingLifetime { get; set; }
    public float DamageMultiplier { get; set; } = 1.0f;
    public float DamageBuffRemaining { get; set; }
    public float MoveSpeedMultiplier { get; set; } = 1.0f;
    public float SlowRemaining { get; set; }
    public float AttackRateMultiplier { get; set; } = 1.0f;
    public float AttackRateBuffRemaining { get; set; }
    public float IncomingDamageMultiplier { get; set; } = 1.0f;
    public float IncomingDamageDebuffRemaining { get; set; }
    public float DisabledRemaining { get; set; }
    public float? DiversionX { get; set; }
    public float? DiversionY { get; set; }
    public float DiversionRemaining { get; set; }
    public bool IsDestroyed => HitPoints <= 0;

    public void RecordKill()
    {
        var previousLevel = VeterancyLevel;
        KillCount++;
        VeterancyKills++;

        if (VeterancyLevel > previousLevel)
        {
            var healthBonus = Math.Max(1, MaxHitPoints / 10);
            MaxHitPoints += healthBonus;
            HitPoints += healthBonus;
        }
    }
}
