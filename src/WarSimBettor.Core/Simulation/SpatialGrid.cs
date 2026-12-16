using System.Globalization;

namespace WarSimBettor.Core.Simulation;

public sealed class SpatialGrid
{
    private readonly int _cellSize;
    private readonly Dictionary<(int X, int Y), List<int>> _buckets = [];

    public SpatialGrid(int cellSize = 16)
    {
        _cellSize = cellSize;
    }

    public int CellSize => _cellSize;

    public void Rebuild(IReadOnlyList<SimUnit> units)
    {
        _buckets.Clear();
        for (var i = 0; i < units.Count; i++)
        {
            var unit = units[i];
            if (unit.IsDestroyed)
            {
                continue;
            }

            var key = ((int)MathF.Floor(unit.X / _cellSize),
                       (int)MathF.Floor(unit.Y / _cellSize));
            if (!_buckets.TryGetValue(key, out var bucket))
            {
                bucket = [];
                _buckets.Add(key, bucket);
            }

            bucket.Add(i);
        }
    }

    public IEnumerable<int> Query(SimUnit unit, float radius)
    {
        var startX = (int)MathF.Floor((unit.X - radius) / _cellSize);
        var endX = (int)MathF.Floor((unit.X + radius) / _cellSize);
        var startY = (int)MathF.Floor((unit.Y - radius) / _cellSize);
        var endY = (int)MathF.Floor((unit.Y + radius) / _cellSize);

        for (var y = startY; y <= endY; y++)
        {
            for (var x = startX; x <= endX; x++)
            {
                if (_buckets.TryGetValue((x, y), out var bucket))
                {
                    foreach (var index in bucket)
                    {
                        yield return index;
                    }
                }
            }
        }
    }
}
