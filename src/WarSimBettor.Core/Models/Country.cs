namespace WarSimBettor.Core.Models;

public sealed class Country
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required Faction Faction { get; init; }
    public int BasePower { get; init; }
    public int CurrentPower { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    public required string Doctrine { get; init; }
    public required string SignatureTrait { get; init; }
}
