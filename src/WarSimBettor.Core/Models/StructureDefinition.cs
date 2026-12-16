namespace WarSimBettor.Core.Models;

public sealed class StructureDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public int HitPoints { get; init; }
    public bool IsMilitaryTarget { get; init; }
    public bool IsDestructible { get; init; } = true;
}
