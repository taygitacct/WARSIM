using WarSimBettor.Core.Models;

namespace WarSimBettor.Core.Economy;

public sealed class OddsCalculator
{
    public OddsSnapshot Calculate(Country allied, Country pact, float houseEdge = 0.05f)
    {
        var alliedRating = Math.Max(1, allied.CurrentPower);
        var pactRating = Math.Max(1, pact.CurrentPower);
        var alliedProbability = alliedRating / (float)(alliedRating + pactRating);
        var pactProbability = 1.0f - alliedProbability;

        var alliedOdds = Math.Clamp(
            (1.0f / alliedProbability) * (1.0f - houseEdge),
            1.10f,
            12.0f);
        var pactOdds = Math.Clamp(
            (1.0f / pactProbability) * (1.0f - houseEdge),
            1.10f,
            12.0f);

        return new OddsSnapshot(
            alliedProbability,
            pactProbability,
            alliedOdds,
            pactOdds);
    }
}
