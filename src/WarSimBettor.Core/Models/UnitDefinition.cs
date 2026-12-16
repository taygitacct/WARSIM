namespace WarSimBettor.Core.Models;

public sealed class UnitDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string CountryId { get; init; }
    public required UnitRole Role { get; init; }
    public required UnitTargetType TargetType { get; init; }
    public int HitPoints { get; init; }
    public int Armor { get; init; }
    public float MoveSpeed { get; init; }
    public int AttackDamage { get; init; }
    public float AttackRange { get; init; }
    public float FireRate { get; init; }
    public float SplashRadius { get; init; }
    public int SpawnCost { get; init; }
}
