using WarSimBettor.Core.Models;

namespace WarSimBettor.Core.Economy;

public enum BetSide
{
    Allied,
    Pact
}

public sealed record BetRecord(
    BetSide Side,
    int Stake,
    float DecimalOdds,
    bool IsLive);

public sealed record OddsSnapshot(
    float AlliedProbability,
    float PactProbability,
    float AlliedDecimalOdds,
    float PactDecimalOdds);

public sealed record LiveOddsSnapshot(
    float MomentumScore,
    float AlliedOdds,
    float PactOdds);
