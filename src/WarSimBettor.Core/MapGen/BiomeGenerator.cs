using WarSimBettor.Core.Models;

namespace WarSimBettor.Core.MapGen;

public sealed class BiomeGenerator
{
    private const int DistrictSize = 32;
    private static readonly BiomeType[] BiomePalette =
    [
        BiomeType.Urban,
        BiomeType.Space,
        BiomeType.Forest,
        BiomeType.Commercial,
        BiomeType.Suburban
    ];

    public BattleMap Generate(int width = 256, int height = 256, int? seed = null)
    {
        if (width < 64 || height < 64)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Battle maps must be at least 64x64 tiles.");
        }

        var random = new Random(seed ?? Environment.TickCount);
        var map = new BattleMap(width, height);
        var districtsWide = (width + DistrictSize - 1) / DistrictSize;
        var districtsHigh = (height + DistrictSize - 1) / DistrictSize;
        var districtBiomes = CreateDistrictBiomes(districtsWide, districtsHigh, random);

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                map.Tiles[(y * width) + x] = new Tile
                {
                    Biome = districtBiomes[(y / DistrictSize * districtsWide) + x / DistrictSize],
                    X = x,
                    Y = y,
                    HitPoints = 100,
                    IsRoad = IsRoadTile(x, y, width, height)
                };
            }
        }

        AddMilitaryBase(map, 12, 12, Faction.Allied, "Allied Command Complex");
        AddMilitaryBase(map, width - 21, height - 21, Faction.Pact, "Pact Military Base");
        AddCivilianDistricts(map, random);
        return map;
    }

    private static BiomeType[] CreateDistrictBiomes(int width, int height, Random random)
    {
        var count = width * height;
        var biomes = Enumerable.Range(0, count)
            .Select(index => BiomePalette[index % BiomePalette.Length])
            .OrderBy(_ => random.Next())
            .ToArray();
        return biomes;
    }

    private static bool IsRoadTile(int x, int y, int width, int height)
    {
        var majorRoadX = x % 64 < 2 ||
                         Math.Abs(x - width / 2) <= 2 ||
                         Math.Abs(x - width / 4) <= 1 ||
                         Math.Abs(x - width * 3 / 4) <= 1;
        var majorRoadY = y % 64 < 2 ||
                         Math.Abs(y - height / 2) <= 2 ||
                         Math.Abs(y - height / 4) <= 1 ||
                         Math.Abs(y - height * 3 / 4) <= 1;
        return majorRoadX || majorRoadY;
    }

    private static void AddCivilianDistricts(BattleMap map, Random random)
    {
        var occupied = new HashSet<(int X, int Y)>();
        var nextId = 0;
        for (var y = 7; y < map.Height - 7; y += 8)
        {
            for (var x = 7; x < map.Width - 7; x += 8)
            {
                if (IsNearMilitaryBase(x, y, map.Width, map.Height))
                {
                    continue;
                }

                var tile = map[x, y];
                var chance = tile.Biome switch
                {
                    BiomeType.Urban => 0.62,
                    BiomeType.Commercial => 0.55,
                    BiomeType.Suburban => 0.34,
                    BiomeType.Space => 0.24,
                    BiomeType.Forest => 0.28,
                    _ => 0.0
                };
                if (tile.IsRoad || random.NextDouble() > chance)
                {
                    continue;
                }

                var placement = GetCivilianPlacement(tile.Biome, random);
                var jitterX = random.Next(-2, 3);
                var jitterY = random.Next(-2, 3);
                TryAddCivilianStructure(
                    map,
                    occupied,
                    placement.Name,
                    x + jitterX,
                    y + jitterY,
                    placement.Width,
                    placement.Height,
                    placement.HitPoints,
                    placement.IsExplosive,
                    ref nextId);
            }
        }
    }

    private static (string Name, int Width, int Height, int HitPoints, bool IsExplosive)
        GetCivilianPlacement(BiomeType biome, Random random) =>
        biome switch
        {
            BiomeType.Urban => random.Next(5) switch
            {
                0 => ("Apartment Block", 3, 3, 900, false),
                1 => ("Office Tower", 3, 4, 1100, false),
                2 => ("City Hall", 3, 3, 1000, false),
                3 => ("Streetlight", 1, 1, 90, false),
                _ => ("Parked Sedan", 1, 1, 120, false)
            },
            BiomeType.Commercial => random.Next(7) switch
            {
                0 => ("Shopping Mall", 4, 4, 1400, false),
                1 => ("Warehouse", 4, 3, 1200, false),
                2 => ("Gas Station", 2, 2, 350, true),
                3 => ("Truck Depot", 3, 2, 750, false),
                4 => ("Shipping Container", 2, 1, 420, false),
                5 => ("Delivery Truck", 2, 1, 180, false),
                _ => ("Fuel Tank", 1, 2, 280, true)
            },
            BiomeType.Suburban => random.Next(7) switch
            {
                0 => ("Family Home", 2, 2, 600, false),
                1 => ("School", 3, 3, 900, false),
                2 => ("Garage", 2, 2, 420, false),
                3 => ("Parked Sedan", 1, 1, 120, false),
                4 => ("Backyard Pool", 2, 2, 260, false),
                5 => ("School Bus", 2, 1, 200, false),
                _ => ("Picket Fence", 3, 1, 100, false)
            },
            BiomeType.Forest => random.Next(6) switch
            {
                0 => ("Pine Tree", 1, 1, 180, false),
                1 => ("Pine Tree", 1, 1, 180, false),
                2 => ("Forest Lodge", 2, 2, 480, false),
                3 => ("Watchtower", 1, 2, 360, false),
                4 => ("Boulder", 1, 1, 240, false),
                _ => ("Logging Cabin", 2, 2, 480, false)
            },
            _ => random.Next(5) switch
            {
                0 => ("Habitat Dome", 3, 3, 1000, false),
                1 => ("Solar Array", 3, 2, 450, false),
                2 => ("Oxygen Tank", 1, 2, 220, true),
                3 => ("Rover", 1, 1, 150, false),
                _ => ("Landing Pad", 4, 4, 800, false)
            }
        };

    private static bool IsNearMilitaryBase(int x, int y, int width, int height) =>
        (x < 28 && y < 28) ||
        (x > width - 28 && y > height - 28);

    private static void TryAddCivilianStructure(
        BattleMap map,
        HashSet<(int X, int Y)> occupied,
        string name,
        int x,
        int y,
        int width,
        int height,
        int hitPoints,
        bool isExplosive,
        ref int nextId)
    {
        if (x < 1 || y < 1 || x + width >= map.Width - 1 || y + height >= map.Height - 1)
        {
            return;
        }

        for (var tileY = y; tileY < y + height; tileY++)
        {
            for (var tileX = x; tileX < x + width; tileX++)
            {
                if (map[tileX, tileY].IsRoad || occupied.Contains((tileX, tileY)))
                {
                    return;
                }
            }
        }

        for (var tileY = y; tileY < y + height; tileY++)
        {
            for (var tileX = x; tileX < x + width; tileX++)
            {
                occupied.Add((tileX, tileY));
            }
        }

        map.Structures.Add(new MapStructure
        {
            Id = $"civilian_{nextId++}",
            Name = name,
            X = x,
            Y = y,
            Width = width,
            Height = height,
            MaxHitPoints = hitPoints,
            HitPoints = hitPoints,
            IsExplosive = isExplosive
        });
    }

    private static void AddMilitaryBase(BattleMap map, int originX, int originY, Faction faction, string name)
    {
        map.Structures.Add(new MapStructure
        {
            Id = faction + "_command",
            Name = name,
            X = originX + 2,
            Y = originY + 2,
            Width = 5,
            Height = 5,
            MaxHitPoints = 5000,
            HitPoints = 5000,
            Faction = faction,
            IsCommandCenter = true,
            IsMilitaryTarget = true
        });

        var structureNames = new[]
        {
            "War Factory",
            "Barracks",
            "Airfield",
            "SAM Site",
            "Pillbox",
            "Pillbox"
        };

        var positions = new[]
        {
            (0, 0), (6, 0), (0, 6), (6, 6),
            (3, 0), (3, 7)
        };

        for (var i = 0; i < structureNames.Length; i++)
        {
            var (dx, dy) = positions[i];
            var isDefense = structureNames[i].Contains("SAM") || structureNames[i].Contains("Pillbox");
            var structureWidth = isDefense ? 2 : 3;
            var structureHeight = isDefense ? 2 : 3;
            var mirrored = faction == Faction.Pact;
            var x = originX + (mirrored ? 9 - dx - structureWidth : dx);
            var y = originY + (mirrored ? 9 - dy - structureHeight : dy);
            map.Structures.Add(new MapStructure
            {
                Id = faction + "_" + i,
                Name = structureNames[i],
                X = x,
                Y = y,
                Width = structureWidth,
                Height = structureHeight,
                MaxHitPoints = isDefense ? 800 : 1400,
                HitPoints = isDefense ? 800 : 1400,
                Faction = faction,
                IsMilitaryTarget = true
            });
        }
    }
}
