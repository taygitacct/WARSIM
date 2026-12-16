using WarSimBettor.Core.Models;

namespace WarSimBettor.Core.Economy;

public sealed class LiveOddsCalculator
{
    public LiveOddsSnapshot Calculate(
        float alliedUnitValueRatio,
        float alliedBaseHealthRatio,
        float alliedMapControlRatio)
    {
        var momentum = Math.Clamp(
            alliedUnitValueRatio * 0.50f +
            alliedBaseHealthRatio * 0.35f +
            alliedMapControlRatio * 0.15f,
            0.0f,
            1.0f);

        var alliedProbability = Math.Clamp(momentum, 0.05f, 0.95f);
        var pactProbability = 1.0f - alliedProbability;
        var alliedOdds = Math.Clamp((1.0f / alliedProbability) * 0.95f, 1.10f, 12.0f);
        var pactOdds = Math.Clamp((1.0f / pactProbability) * 0.95f, 1.10f, 12.0f);

        return new LiveOddsSnapshot(momentum, alliedOdds, pactOdds);
    }
}
