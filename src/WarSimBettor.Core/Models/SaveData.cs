namespace WarSimBettor.Core.Models;

public sealed class SaveData
{
    public PlayerProfile Player { get; init; } = new();
    public Dictionary<string, Country> Countries { get; init; } = [];
    public List<MatchRecord> MatchHistory { get; init; } = [];
}
