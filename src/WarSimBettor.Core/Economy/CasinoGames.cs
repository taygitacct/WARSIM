using WarSimBettor.Core.Models;

namespace WarSimBettor.Core.Economy;

public enum BlackjackStatus
{
    Idle,
    PlayerTurn,
    Settled
}

public enum CardSuit
{
    Clubs,
    Diamonds,
    Hearts,
    Spades
}

public sealed record PlayingCard(string Rank, CardSuit Suit)
{
    public int Value => Rank switch
    {
        "A" => 11,
        "K" or "Q" or "J" => 10,
        _ => int.Parse(Rank)
    };
}

public sealed class BlackjackGame
{
    private const int MaximumStake = 5000;
    private readonly PlayerProfile _player;
    private readonly Random _random;
    private readonly List<PlayingCard> _deck = [];
    private readonly List<PlayingCard> _playerCards = [];
    private readonly List<PlayingCard> _dealerCards = [];
    private bool _canDouble;

    public BlackjackGame(PlayerProfile player, int? seed = null)
    {
        _player = player;
        _random = new Random(seed ?? Environment.TickCount);
    }

    public BlackjackStatus Status { get; private set; }
    public int Stake { get; private set; }
    public IReadOnlyList<PlayingCard> PlayerCards => _playerCards;
    public IReadOnlyList<PlayingCard> DealerCards => _dealerCards;
    public int PlayerTotal => GetTotal(_playerCards);
    public int DealerTotal => GetTotal(_dealerCards);
    public string LastResult { get; private set; } = string.Empty;

    public bool StartRound(int stake)
    {
        if (Status == BlackjackStatus.PlayerTurn ||
            stake <= 0 ||
            stake > MaximumStake ||
            stake > _player.Credits)
        {
            return false;
        }

        _player.Credits -= stake;
        _player.TotalWagered += stake;
        Stake = stake;
        _playerCards.Clear();
        _dealerCards.Clear();
        BuildAndShuffleDeck();
        _playerCards.Add(DrawCard());
        _dealerCards.Add(DrawCard());
        _playerCards.Add(DrawCard());
        _dealerCards.Add(DrawCard());
        _canDouble = true;
        Status = BlackjackStatus.PlayerTurn;
        LastResult = "YOUR TURN";

        var playerNatural = PlayerTotal == 21;
        var dealerNatural = DealerTotal == 21;
        if (playerNatural || dealerNatural)
        {
            if (playerNatural && dealerNatural)
            {
                Finish("PUSH", Stake);
            }
            else if (playerNatural)
            {
                Finish("BLACKJACK", Stake * 5 / 2);
            }
            else
            {
                Finish("DEALER BLACKJACK", 0);
            }
        }

        return true;
    }

    public bool Hit()
    {
        if (Status != BlackjackStatus.PlayerTurn)
        {
            return false;
        }

        _canDouble = false;
        _playerCards.Add(DrawCard());
        if (PlayerTotal > 21)
        {
            Finish("BUST", 0);
        }
        else if (PlayerTotal == 21)
        {
            Stand();
        }

        return true;
    }

    public bool Stand()
    {
        if (Status != BlackjackStatus.PlayerTurn)
        {
            return false;
        }

        while (DealerTotal < 17)
        {
            _dealerCards.Add(DrawCard());
        }

        if (DealerTotal > 21 || PlayerTotal > DealerTotal)
        {
            Finish("YOU WIN", Stake * 2);
        }
        else if (PlayerTotal == DealerTotal)
        {
            Finish("PUSH", Stake);
        }
        else
        {
            Finish("DEALER WINS", 0);
        }

        return true;
    }

    public bool DoubleDown()
    {
        if (Status != BlackjackStatus.PlayerTurn || !_canDouble || _player.Credits < Stake)
        {
            return false;
        }

        _player.Credits -= Stake;
        _player.TotalWagered += Stake;
        Stake *= 2;
        _canDouble = false;
        _playerCards.Add(DrawCard());
        if (PlayerTotal > 21)
        {
            Finish("BUST", 0);
            return true;
        }

        Stand();
        return true;
    }

    private void BuildAndShuffleDeck()
    {
        _deck.Clear();
        var ranks = new[] { "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };
        foreach (var suit in Enum.GetValues<CardSuit>())
        {
            foreach (var rank in ranks)
            {
                _deck.Add(new PlayingCard(rank, suit));
            }
        }

        for (var i = _deck.Count - 1; i > 0; i--)
        {
            var j = _random.Next(i + 1);
            (_deck[i], _deck[j]) = (_deck[j], _deck[i]);
        }
    }

    private PlayingCard DrawCard()
    {
        var lastIndex = _deck.Count - 1;
        var card = _deck[lastIndex];
        _deck.RemoveAt(lastIndex);
        return card;
    }

    private void Finish(string result, int grossPayout)
    {
        LastResult = result;
        Status = BlackjackStatus.Settled;
        CasinoPayout.Credit(_player, grossPayout);
    }

    private static int GetTotal(IReadOnlyCollection<PlayingCard> cards)
    {
        var total = cards.Sum(card => card.Value);
        var aces = cards.Count(card => card.Rank == "A");
        while (total > 21 && aces-- > 0)
        {
            total -= 10;
        }

        return total;
    }
}

public enum RouletteBetType
{
    StraightUp,
    Red,
    Black,
    Odd,
    Even,
    FirstDozen,
    SecondDozen,
    ThirdDozen
}

public sealed record RouletteBet(RouletteBetType Type, int Stake, int Number = 0);

public sealed record RouletteSpinResult(int Number, string Color, bool Won, int GrossPayout);

public sealed class RouletteGame
{
    private const int MaximumStake = 5000;
    private readonly PlayerProfile _player;
    private readonly Random _random;

    public RouletteGame(PlayerProfile player, int? seed = null)
    {
        _player = player;
        _random = new Random(seed ?? Environment.TickCount);
    }

    public RouletteSpinResult? Spin(RouletteBet bet)
    {
        if (bet.Stake <= 0 ||
            bet.Stake > MaximumStake ||
            bet.Stake > _player.Credits ||
            (bet.Type == RouletteBetType.StraightUp && bet.Number is < 0 or > 36))
        {
            return null;
        }

        _player.Credits -= bet.Stake;
        _player.TotalWagered += bet.Stake;
        var number = _random.Next(37);
        var color = GetColor(number);
        var won = bet.Type switch
        {
            RouletteBetType.StraightUp => number == bet.Number,
            RouletteBetType.Red => color == "RED",
            RouletteBetType.Black => color == "BLACK",
            RouletteBetType.Odd => number != 0 && number % 2 == 1,
            RouletteBetType.Even => number != 0 && number % 2 == 0,
            RouletteBetType.FirstDozen => number is >= 1 and <= 12,
            RouletteBetType.SecondDozen => number is >= 13 and <= 24,
            RouletteBetType.ThirdDozen => number is >= 25 and <= 36,
            _ => false
        };
        var grossPayout = won
            ? bet.Stake * (bet.Type switch
            {
                RouletteBetType.StraightUp => 36,
                RouletteBetType.FirstDozen or RouletteBetType.SecondDozen or RouletteBetType.ThirdDozen => 3,
                _ => 2
            })
            : 0;
        CasinoPayout.Credit(_player, grossPayout);
        return new RouletteSpinResult(number, color, won, grossPayout);
    }

    private static string GetColor(int number)
    {
        if (number == 0)
        {
            return "GREEN";
        }

        return RedNumbers.Contains(number) ? "RED" : "BLACK";
    }

    private static readonly HashSet<int> RedNumbers =
    [
        1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36
    ];
}

public enum PrizeType
{
    DoubleCredits,
    Jackpot,
    InterventionToken,
    IntelPass,
    HalfRefund,
    Bust
}

public sealed record PrizeWheelResult(PrizeType Prize, int CreditsAwarded, string Message);

public sealed class PrizeWheelGame
{
    private const int EntryFee = 100;
    private static readonly PrizeType[] Segments =
    [
        PrizeType.DoubleCredits, PrizeType.DoubleCredits, PrizeType.Jackpot,
        PrizeType.InterventionToken, PrizeType.InterventionToken,
        PrizeType.IntelPass, PrizeType.IntelPass,
        PrizeType.HalfRefund, PrizeType.HalfRefund,
        PrizeType.Bust, PrizeType.Bust, PrizeType.Bust
    ];

    private static readonly string[] InterventionIds =
    [
        "operation_fortitude", "enigma_intercept", "rasputitsa", "berlin_airlift",
        "doolittle_morale_strike", "operation_bodyguard", "scorched_earth",
        "operation_mincemeat", "window_chaff", "navajo_code_talkers"
    ];

    private readonly PlayerProfile _player;
    private readonly Random _random;

    public PrizeWheelGame(PlayerProfile player, int? seed = null)
    {
        _player = player;
        _random = new Random(seed ?? Environment.TickCount);
    }

    public PrizeWheelResult? Spin()
    {
        if (_player.Credits < EntryFee)
        {
            return null;
        }

        _player.Credits -= EntryFee;
        _player.TotalWagered += EntryFee;
        var prize = Segments[_random.Next(Segments.Length)];
        var payout = prize switch
        {
            PrizeType.DoubleCredits => 200,
            PrizeType.Jackpot => 500,
            PrizeType.IntelPass => AwardIntelPass(),
            PrizeType.InterventionToken => AwardInterventionToken(),
            PrizeType.HalfRefund => 50,
            _ => 0
        };

        CasinoPayout.Credit(_player, payout);
        var message = prize switch
        {
            PrizeType.DoubleCredits => "2X CREDITS",
            PrizeType.Jackpot => "5X JACKPOT",
            PrizeType.InterventionToken => "FREE INTERVENTION TOKEN",
            PrizeType.IntelPass => "FREE INTEL PASS",
            PrizeType.HalfRefund => "HALF REFUND",
            _ => "BUST"
        };
        return new PrizeWheelResult(prize, payout, message);
    }

    private int AwardIntelPass()
    {
        _player.IntelPasses++;
        return 0;
    }

    private int AwardInterventionToken()
    {
        var interventionId = InterventionIds[_random.Next(InterventionIds.Length)];
        _player.OwnedInterventionTokens.Add(interventionId);
        return 0;
    }
}

public static class CasinoPayout
{
    public static int Credit(PlayerProfile player, int grossPayout)
    {
        if (grossPayout <= 0)
        {
            return 0;
        }

        player.TotalWon += grossPayout;
        var debtPayment = Math.Min(player.Debt, grossPayout);
        player.Debt -= debtPayment;
        var credited = grossPayout - debtPayment;
        player.Credits += credited;
        return credited;
    }
}

public sealed class LoanShark
{
    private const int LoanAmount = 500;
    private const int RepaymentAmount = 600;

    public bool TakeLoan(PlayerProfile player)
    {
        if (player.Credits != 0 || player.Debt > 0)
        {
            return false;
        }

        player.Credits += LoanAmount;
        player.Debt = RepaymentAmount;
        return true;
    }
}
