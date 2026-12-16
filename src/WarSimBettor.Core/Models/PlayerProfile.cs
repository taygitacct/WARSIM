namespace WarSimBettor.Core.Models;

public sealed class PlayerProfile
{
    public int Credits { get; set; } = 2500;
    public int Debt { get; set; }
    public int TotalWagered { get; set; }
    public int TotalWon { get; set; }
    public List<string> UnlockedInterventions { get; init; } = [];
    public int VipTier { get; set; }
    public List<string> OwnedInterventionTokens { get; init; } = [];
    public int IntelPasses { get; set; }
    public List<string> UnlockedWarRoomCosmetics { get; init; } = ["standard"];
    public string ActiveWarRoomCosmetic { get; set; } = "standard";
}
