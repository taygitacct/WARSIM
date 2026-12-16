using WarSimBettor.Core.Models;

namespace WarSimBettor.Core.Simulation;

public sealed class BattleAnalytics
{
    public int AlliedKills { get; internal set; }
    public int PactKills { get; internal set; }
    public int AlliedLosses { get; internal set; }
    public int PactLosses { get; internal set; }
    public int AlliedUnitCostLost { get; internal set; }
    public int PactUnitCostLost { get; internal set; }
    public int AlliedGroundCellsHeld { get; internal set; }
    public int PactGroundCellsHeld { get; internal set; }
    public int ContestedGroundCells { get; internal set; }
    public float AlliedDistanceTravelled { get; internal set; }
    public float PactDistanceTravelled { get; internal set; }
    public int AlliedStructuresDestroyed { get; internal set; }
    public int PactStructuresDestroyed { get; internal set; }

    internal void RecordUnitDestroyed(SimUnit victim, Faction killer)
    {
        if (victim.IsDecoy)
        {
            return;
        }

        if (victim.Faction == Faction.Allied)
        {
            AlliedLosses++;
            AlliedUnitCostLost += victim.Definition.SpawnCost;
        }
        else
        {
            PactLosses++;
            PactUnitCostLost += victim.Definition.SpawnCost;
        }

        if (killer == Faction.Allied)
        {
            AlliedKills++;
        }
        else
        {
            PactKills++;
        }
    }

    internal void RecordDistance(Faction faction, float distance)
    {
        if (faction == Faction.Allied)
        {
            AlliedDistanceTravelled += distance;
        }
        else
        {
            PactDistanceTravelled += distance;
        }
    }
}

public sealed record BattleAnalyticsSnapshot(
    float DurationSeconds,
    int AlliedUnitsAlive,
    int PactUnitsAlive,
    int AlliedKills,
    int PactKills,
    int AlliedLosses,
    int PactLosses,
    int AlliedUnitCostLost,
    int PactUnitCostLost,
    int AlliedUnitValueRemaining,
    int PactUnitValueRemaining,
    float AlliedDistanceTravelled,
    float PactDistanceTravelled,
    int AlliedGroundCellsHeld,
    int PactGroundCellsHeld,
    int ContestedGroundCells,
    int AlliedStructuresDestroyed,
    int PactStructuresDestroyed);
