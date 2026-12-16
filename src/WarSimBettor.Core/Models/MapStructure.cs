namespace WarSimBettor.Core.Models;

public sealed class MapStructure
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public int X { get; init; }
    public int Y { get; init; }
    public int Width { get; init; } = 1;
    public int Height { get; init; } = 1;
    public int MaxHitPoints { get; init; }
    public int HitPoints { get; set; }
    public float Cooldown { get; set; }
    public Faction? Faction { get; init; }
    public string? CountryId { get; set; }
    public bool IsMilitaryTarget { get; init; }
    public bool IsCommandCenter { get; init; }
    public bool IsExplosive { get; init; }
    public bool IsDestroyed => HitPoints <= 0;

    public bool ApplyDamage(int damage)
    {
        var wasAlive = HitPoints > 0;
        HitPoints = Math.Max(0, HitPoints - Math.Max(0, damage));
        return wasAlive && HitPoints == 0;
    }
}
