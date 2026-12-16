using WarSimBettor.Core.Models;
using WarSimBettor.Core.Simulation;

namespace WarSimBettor.Core.Economy;

public sealed class Intervention
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string HistoricalBasis { get; init; }
    public required string Effect { get; init; }
    public int Cost { get; init; }
    public float DurationSeconds { get; init; }
}

public sealed class InterventionSystem
{
    private readonly PlayerProfile _player;

    public InterventionSystem(PlayerProfile player)
    {
        _player = player;
    }

    public bool CanExecute(Intervention intervention) =>
        !string.IsNullOrWhiteSpace(intervention.Id) &&
        intervention.Cost > 0 &&
        (_player.UnlockedInterventions.Contains(intervention.Id) ||
         _player.OwnedInterventionTokens.Contains(intervention.Id)) &&
        (_player.OwnedInterventionTokens.Contains(intervention.Id) ||
         _player.Credits >= intervention.Cost);

    public bool Execute(
        Intervention intervention,
        BattleSimulator battle,
        Faction backedFaction,
        float targetX,
        float targetY)
    {
        if (!CanExecute(intervention) ||
            !battle.ApplyIntervention(intervention.Id, backedFaction, targetX, targetY))
        {
            return false;
        }

        if (!_player.OwnedInterventionTokens.Remove(intervention.Id))
        {
            _player.Credits -= intervention.Cost;
        }

        return true;
    }
}
