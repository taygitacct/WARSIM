using WarSimBettor.Core.Models;

namespace WarSimBettor.Core.Economy;

public sealed class BettingEngine
{
    private readonly PlayerProfile _player;
    private readonly OddsCalculator _oddsCalculator = new();

    public BettingEngine(PlayerProfile player)
    {
        _player = player;
    }

    public List<BetRecord> Bets { get; } = [];

    public OddsSnapshot GetPreBattleOdds(Country allied, Country pact)
    {
        return _oddsCalculator.Calculate(allied, pact);
    }

    public bool PlaceBet(BetRecord bet)
    {
        if (bet.Stake <= 0 ||
            !float.IsFinite(bet.DecimalOdds) ||
            bet.DecimalOdds < 1.10f ||
            bet.Stake > _player.Credits)
        {
            return false;
        }

        _player.Credits -= bet.Stake;
        _player.TotalWagered += bet.Stake;
        Bets.Add(bet);
        return true;
    }

    public int Settle(BetSide winningSide)
    {
        var payout = 0;
        foreach (var bet in Bets)
        {
            if (bet.Side != winningSide)
            {
                continue;
            }

            var returnAmount = (int)MathF.Round(bet.Stake * bet.DecimalOdds);
            payout += CasinoPayout.Credit(_player, returnAmount);
        }

        Bets.Clear();
        return payout;
    }
}
