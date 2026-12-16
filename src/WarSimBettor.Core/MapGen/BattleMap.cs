using WarSimBettor.Core.Models;

namespace WarSimBettor.Core.MapGen;

public sealed class BattleMap
{
    public int Width { get; }
    public int Height { get; }
    public Tile[] Tiles { get; }
    public List<MapStructure> Structures { get; } = [];
    public int CrateredTileCount { get; private set; }

    public BattleMap(int width, int height)
    {
        Width = width;
        Height = height;
        Tiles = new Tile[width * height];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                Tiles[(y * width) + x] = new Tile
                {
                    Biome = BiomeType.Urban,
                    X = x,
                    Y = y
                };
            }
        }
    }

    public Tile this[int x, int y]
    {
        get
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height)
            {
                throw new ArgumentOutOfRangeException();
            }

            return Tiles[(y * Width) + x];
        }
    }

    public bool Contains(int x, int y) =>
        x >= 0 && y >= 0 && x < Width && y < Height;

    public void ApplyTileDamage(int x, int y, int damage)
    {
        if (!Contains(x, y))
        {
            return;
        }

        var tile = this[x, y];
        var wasCratered = tile.IsCratered;
        tile.ApplyDamage(damage);
        if (!wasCratered && tile.IsCratered)
        {
            CrateredTileCount++;
        }
    }

    public MapStructure? ApplyStructureDamage(int x, int y, int damage)
    {
        foreach (var structure in Structures)
        {
            if (x >= structure.X &&
                x < structure.X + structure.Width &&
                y >= structure.Y &&
                y < structure.Y + structure.Height)
            {
                structure.ApplyDamage(damage);
                return structure;
            }
        }

        return null;
    }
}
