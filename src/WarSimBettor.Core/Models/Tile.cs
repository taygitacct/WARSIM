namespace WarSimBettor.Core.Models;

public sealed class Tile
{
    public required BiomeType Biome { get; init; }
    public int X { get; init; }
    public int Y { get; init; }
    public int HitPoints { get; set; } = 100;
    public bool IsRoad { get; set; }
    public bool IsBurning { get; set; }
    public bool IsCratered { get; set; }

    public void ApplyDamage(int damage)
    {
        HitPoints = Math.Max(0, HitPoints - Math.Max(0, damage));
        if (HitPoints == 0)
        {
            IsCratered = true;
        }
    }
}
