namespace WarSimBettor.Core.Models;

public sealed class MatchRecord
{
    public required string Winner { get; init; }
    public required string Loser { get; init; }
    public required BiomeType Biome { get; init; }
    public bool Upset { get; init; }
    public float DestructionPercent { get; init; }
}
