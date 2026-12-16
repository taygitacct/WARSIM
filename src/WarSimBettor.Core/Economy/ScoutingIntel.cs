using WarSimBettor.Core.Models;

namespace WarSimBettor.Core.Economy;

public sealed record ScoutingIntelResult(
    float MinimumModifier,
    float MaximumModifier,
    string Summary);

public sealed class ScoutingIntel
{
    public bool Purchase(PlayerProfile player, int cost)
    {
        if (player.IntelPasses > 0)
        {
            player.IntelPasses--;
            return true;
        }

        if (cost <= 0 || player.Credits < cost)
        {
            return false;
        }

        player.Credits -= cost;
        return true;
    }

    public ScoutingIntelResult RevealRoll(float rngModifier)
    {
        var minimum = Math.Clamp(rngModifier - 0.10f, -0.25f, 0.25f);
        var maximum = Math.Clamp(rngModifier + 0.10f, -0.25f, 0.25f);
        var prefix = rngModifier >= 0 ? "+" : "";
        return new ScoutingIntelResult(
            minimum,
            maximum,
            $"Sat-Recon: effective modifier {prefix}{rngModifier:P0}, narrowed to {minimum:P0} to {maximum:P0}");
    }
}
