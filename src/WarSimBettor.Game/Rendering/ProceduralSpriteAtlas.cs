using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using WarSimBettor.Core.Models;

namespace WarSimBettor.Game.Rendering;

public sealed class ProceduralSpriteAtlas : IDisposable
{
    public static IReadOnlyList<int> EuropeanRouletteOrder { get; } = Array.AsReadOnly(
    [
        0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23, 10,
        5, 24, 16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26
    ]);

    private static readonly HashSet<int> RedRouletteNumbers =
    [
        1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36
    ];

    private readonly Dictionary<string, Texture2D> _sprites = [];

    public Texture2D RouletteWheel { get; }
    public Texture2D PrizeWheel { get; }

    public ProceduralSpriteAtlas(GraphicsDevice graphicsDevice)
    {
        AddInfantry(graphicsDevice);
        AddVehicles(graphicsDevice);
        AddBuildings(graphicsDevice);
        AddFlags(graphicsDevice);
        RouletteWheel = CreateWheel(graphicsDevice, 37, 96, roulette: true);
        PrizeWheel = CreateWheel(graphicsDevice, 12, 96, roulette: false);
    }

    public Texture2D GetCountryFlag(string countryId) =>
        _sprites.TryGetValue($"flag_{countryId.ToLowerInvariant()}", out var flag)
            ? flag
            : _sprites["flag_default"];

    public Texture2D GetUnit(UnitRole role) => role switch
    {
        UnitRole.Infantry => _sprites["infantry"],
        UnitRole.Recon => _sprites["recon"],
        UnitRole.Artillery => _sprites["artillery"],
        UnitRole.AirSuperiority or UnitRole.Strike => _sprites["fighter"],
        UnitRole.Gunship => _sprites["helicopter"],
        UnitRole.Bomber => _sprites["bomber"],
        UnitRole.Drone => _sprites["drone"],
        _ => _sprites["tank"]
    };

    public Texture2D GetStructure(MapStructure structure)
    {
        if (structure.IsDestroyed)
        {
            return _sprites["rubble"];
        }

        var name = structure.Name.ToLowerInvariant();
        if (name.Contains("streetlight")) return _sprites["streetlight"];
        if (name.Contains("container")) return _sprites["container"];
        if (name.Contains("pool")) return _sprites["pool"];
        if (name.Contains("school bus")) return _sprites["schoolbus"];
        if (name.Contains("fence")) return _sprites["fence"];
        if (name.Contains("boulder")) return _sprites["boulder"];
        if (name.Contains("bridge")) return _sprites["bridge"];
        if (name.Contains("landing pad")) return _sprites["landing"];
        if (name.Contains("command")) return _sprites["command"];
        if (name.Contains("airfield")) return _sprites["airfield"];
        if (name.Contains("sam")) return _sprites["sam"];
        if (name.Contains("pillbox")) return _sprites["pillbox"];
        if (name.Contains("factory") || name.Contains("depot")) return _sprites["factory"];
        if (name.Contains("barracks")) return _sprites["barracks"];
        if (name.Contains("mall") || name.Contains("city hall")) return _sprites["mall"];
        if (name.Contains("office") || name.Contains("apartment")) return _sprites["apartment"];
        if (name.Contains("warehouse")) return _sprites["warehouse"];
        if (name.Contains("gas") || name.Contains("fuel") || name.Contains("oxygen")) return _sprites["fuel"];
        if (name.Contains("tree")) return _sprites["tree"];
        if (name.Contains("dome") || name.Contains("habitat")) return _sprites["dome"];
        if (name.Contains("solar")) return _sprites["solar"];
        if (name.Contains("watchtower")) return _sprites["tower"];
        if (name.Contains("sedan") || name.Contains("rover")) return _sprites["car"];
        if (name.Contains("school") || name.Contains("home") || name.Contains("lodge") || name.Contains("garage")) return _sprites["house"];
        if (name.Contains("vehicle") || name.Contains("truck")) return _sprites["truck"];
        return _sprites["pillbox"];
    }

    private void AddInfantry(GraphicsDevice device)
    {
        Add(device, "infantry", 12, 16, canvas =>
        {
            canvas.Fill(5, 1, 3, 3, Color.White);
            canvas.Fill(4, 3, 5, 2, new Color(170, 190, 160));
            canvas.Fill(4, 5, 5, 6, Color.White);
            canvas.Fill(2, 6, 2, 5, new Color(125, 140, 125));
            canvas.Fill(9, 6, 2, 5, new Color(125, 140, 125));
            canvas.Fill(4, 11, 2, 4, new Color(75, 82, 82));
            canvas.Fill(7, 11, 2, 4, new Color(75, 82, 82));
            canvas.Fill(9, 5, 3, 1, new Color(45, 50, 48));
        });
        Add(device, "recon", 16, 12, canvas =>
        {
            canvas.Fill(1, 3, 14, 6, new Color(120, 150, 125));
            canvas.Fill(3, 2, 10, 7, Color.White);
            canvas.Fill(5, 1, 6, 2, new Color(170, 190, 160));
            canvas.Fill(4, 4, 3, 2, new Color(45, 65, 75));
            canvas.Fill(9, 4, 3, 2, new Color(45, 65, 75));
            canvas.Fill(0, 9, 4, 2, new Color(40, 45, 45));
            canvas.Fill(12, 9, 4, 2, new Color(40, 45, 45));
        });
        Add(device, "drone", 16, 16, canvas =>
        {
            canvas.Fill(6, 6, 4, 4, Color.White);
            canvas.Fill(1, 1, 4, 2, new Color(155, 175, 185));
            canvas.Fill(11, 1, 4, 2, new Color(155, 175, 185));
            canvas.Fill(1, 13, 4, 2, new Color(155, 175, 185));
            canvas.Fill(11, 13, 4, 2, new Color(155, 175, 185));
            canvas.Line(4, 3, 7, 7, new Color(65, 75, 80));
            canvas.Line(12, 3, 9, 7, new Color(65, 75, 80));
            canvas.Line(4, 13, 7, 9, new Color(65, 75, 80));
            canvas.Line(12, 13, 9, 9, new Color(65, 75, 80));
        });
    }

    private void AddVehicles(GraphicsDevice device)
    {
        Add(device, "tank", 24, 18, canvas =>
        {
            canvas.Fill(2, 3, 20, 12, new Color(65, 72, 65));
            canvas.Fill(4, 4, 16, 10, Color.White);
            canvas.Fill(7, 5, 10, 7, new Color(190, 205, 180));
            canvas.Fill(9, 4, 6, 5, new Color(230, 230, 205));
            canvas.Fill(13, 5, 9, 2, new Color(75, 82, 78));
            canvas.Fill(5, 6, 2, 2, new Color(60, 67, 60));
            canvas.Fill(17, 6, 2, 2, new Color(60, 67, 60));
        });
        Add(device, "artillery", 26, 18, canvas =>
        {
            canvas.Fill(2, 4, 18, 11, new Color(65, 72, 65));
            canvas.Fill(4, 4, 14, 9, Color.White);
            canvas.Fill(8, 3, 8, 6, new Color(190, 205, 180));
            canvas.Fill(13, 2, 12, 2, new Color(65, 72, 65));
            canvas.Fill(5, 8, 2, 2, new Color(80, 90, 75));
            canvas.Fill(10, 8, 2, 2, new Color(80, 90, 75));
        });
        Add(device, "fighter", 24, 24, canvas =>
        {
            canvas.Fill(10, 2, 4, 20, Color.White);
            canvas.Fill(2, 9, 20, 5, new Color(200, 210, 195));
            canvas.Fill(6, 8, 4, 7, Color.White);
            canvas.Fill(14, 8, 4, 7, Color.White);
            canvas.Fill(10, 2, 4, 4, new Color(65, 105, 125));
            canvas.Fill(10, 18, 4, 4, new Color(95, 105, 95));
        });
        Add(device, "bomber", 28, 24, canvas =>
        {
            canvas.Fill(12, 2, 4, 20, Color.White);
            canvas.Fill(2, 8, 24, 7, new Color(185, 195, 180));
            canvas.Fill(6, 7, 4, 9, Color.White);
            canvas.Fill(18, 7, 4, 9, Color.White);
            canvas.Fill(12, 2, 4, 4, new Color(65, 105, 125));
            canvas.Fill(10, 17, 8, 3, new Color(85, 95, 90));
        });
        Add(device, "helicopter", 24, 22, canvas =>
        {
            canvas.Fill(7, 8, 11, 8, Color.White);
            canvas.Fill(10, 6, 7, 8, new Color(180, 195, 175));
            canvas.Fill(14, 5, 2, 7, new Color(60, 105, 125));
            canvas.Fill(2, 3, 20, 2, new Color(60, 65, 60));
            canvas.Fill(11, 2, 2, 6, new Color(60, 65, 60));
            canvas.Fill(18, 10, 5, 2, new Color(70, 80, 70));
            canvas.Fill(8, 17, 2, 2, new Color(55, 60, 55));
            canvas.Fill(16, 17, 2, 2, new Color(55, 60, 55));
        });
        Add(device, "truck", 24, 18, canvas =>
        {
            canvas.Fill(2, 4, 13, 10, Color.White);
            canvas.Fill(15, 7, 7, 7, new Color(180, 195, 175));
            canvas.Fill(16, 8, 4, 3, new Color(55, 95, 115));
            canvas.Fill(4, 5, 8, 2, new Color(205, 215, 195));
            canvas.Fill(4, 14, 4, 3, new Color(40, 45, 45));
            canvas.Fill(17, 14, 4, 3, new Color(40, 45, 45));
        });
    }

    private void AddBuildings(GraphicsDevice device)
    {
        Add(device, "house", 32, 32, canvas =>
        {
            canvas.Fill(3, 13, 27, 16, new Color(105, 88, 70));
            canvas.Polygon(
                [(2, 14), (16, 3), (30, 14), (27, 18), (5, 18)],
                new Color(145, 66, 54));
            canvas.Fill(7, 18, 7, 7, new Color(210, 190, 155));
            canvas.Fill(19, 18, 7, 7, new Color(210, 190, 155));
            canvas.Fill(9, 20, 3, 4, new Color(65, 120, 145));
            canvas.Fill(20, 20, 4, 4, new Color(65, 120, 145));
            canvas.Fill(14, 22, 4, 7, new Color(75, 65, 55));
        });
        Add(device, "apartment", 32, 32, canvas =>
        {
            canvas.Fill(3, 3, 26, 27, new Color(58, 65, 70));
            canvas.Fill(6, 5, 20, 23, new Color(145, 150, 145));
            canvas.Fill(6, 5, 20, 3, new Color(185, 185, 165));
            for (var y = 10; y < 24; y += 6)
            {
                for (var x = 9; x < 24; x += 6)
                {
                    canvas.Fill(x, y, 3, 3, new Color(55, 105, 130));
                }
            }
            canvas.Fill(14, 24, 5, 4, new Color(55, 60, 60));
        });
        Add(device, "warehouse", 32, 32, canvas =>
        {
            canvas.Fill(2, 8, 28, 21, new Color(55, 65, 70));
            canvas.Fill(5, 5, 22, 8, new Color(115, 130, 135));
            canvas.Fill(6, 14, 20, 14, new Color(145, 150, 140));
            canvas.Fill(8, 18, 7, 10, new Color(65, 80, 85));
            canvas.Fill(17, 18, 7, 10, new Color(65, 80, 85));
            canvas.Line(5, 14, 27, 14, new Color(195, 195, 175));
        });
        Add(device, "mall", 32, 32, canvas =>
        {
            canvas.Fill(2, 7, 28, 23, new Color(65, 70, 73));
            canvas.Fill(4, 5, 24, 5, new Color(180, 135, 80));
            canvas.Fill(5, 12, 22, 13, new Color(155, 160, 150));
            for (var x = 7; x < 26; x += 5)
            {
                canvas.Fill(x, 14, 3, 8, new Color(55, 115, 145));
            }
            canvas.Fill(13, 23, 7, 7, new Color(50, 58, 62));
        });
        Add(device, "fuel", 32, 32, canvas =>
        {
            canvas.Fill(3, 17, 26, 12, new Color(70, 75, 75));
            canvas.Fill(6, 12, 12, 8, new Color(195, 195, 175));
            canvas.Fill(4, 9, 25, 4, new Color(175, 55, 50));
            canvas.Fill(7, 13, 10, 4, new Color(65, 110, 135));
            canvas.Fill(21, 17, 4, 8, new Color(220, 205, 165));
            canvas.Fill(25, 19, 2, 6, new Color(55, 60, 60));
            canvas.Fill(5, 27, 5, 2, new Color(45, 50, 50));
        });
        Add(device, "tree", 24, 28, canvas =>
        {
            canvas.Fill(10, 16, 5, 10, new Color(90, 65, 45));
            canvas.Polygon(
                [(12, 1), (3, 14), (8, 13), (2, 20), (22, 20), (16, 13), (21, 14)],
                new Color(50, 105, 60));
            canvas.Polygon(
                [(12, 4), (7, 13), (12, 11), (17, 14)],
                new Color(75, 135, 70));
        });
        Add(device, "dome", 32, 32, canvas =>
        {
            canvas.FillCircle(16, 18, 13, new Color(55, 70, 75));
            canvas.FillCircle(16, 16, 12, new Color(80, 145, 165));
            canvas.FillCircle(16, 16, 8, new Color(115, 185, 195));
            canvas.Fill(6, 16, 20, 11, new Color(140, 150, 145));
            canvas.Line(16, 5, 16, 27, new Color(75, 100, 105));
            canvas.Line(6, 17, 26, 17, new Color(75, 100, 105));
            canvas.Fill(14, 21, 4, 6, new Color(50, 65, 70));
        });
        Add(device, "solar", 32, 32, canvas =>
        {
            canvas.Fill(5, 22, 22, 3, new Color(85, 90, 85));
            canvas.Line(9, 20, 9, 26, new Color(80, 85, 80));
            canvas.Line(23, 20, 23, 26, new Color(80, 85, 80));
            canvas.Fill(3, 7, 26, 13, new Color(25, 65, 95));
            for (var x = 7; x < 28; x += 5)
            {
                canvas.Line(x, 8, x, 18, new Color(100, 165, 190));
            }
            canvas.Line(4, 13, 28, 13, new Color(100, 165, 190));
        });
        Add(device, "tower", 24, 32, canvas =>
        {
            canvas.Fill(8, 5, 8, 7, new Color(145, 135, 110));
            canvas.Fill(5, 4, 14, 3, new Color(70, 75, 72));
            canvas.Fill(9, 12, 2, 15, new Color(105, 100, 85));
            canvas.Fill(14, 12, 2, 15, new Color(105, 100, 85));
            canvas.Line(7, 17, 17, 22, new Color(65, 70, 65));
            canvas.Line(17, 17, 7, 22, new Color(65, 70, 65));
            canvas.Fill(5, 27, 14, 3, new Color(65, 70, 65));
        });
        Add(device, "car", 24, 16, canvas =>
        {
            canvas.Fill(2, 5, 20, 8, new Color(45, 50, 50));
            canvas.Fill(5, 4, 13, 7, new Color(175, 75, 60));
            canvas.Fill(8, 3, 7, 3, new Color(65, 115, 140));
            canvas.Fill(5, 12, 4, 3, new Color(30, 35, 38));
            canvas.Fill(16, 12, 4, 3, new Color(30, 35, 38));
        });
        Add(device, "command", 32, 32, canvas =>
        {
            canvas.Fill(2, 4, 28, 25, new Color(45, 55, 60));
            canvas.Fill(5, 7, 22, 18, new Color(120, 135, 135));
            canvas.Fill(9, 10, 14, 12, new Color(70, 105, 115));
            canvas.Fill(13, 2, 6, 7, new Color(195, 175, 115));
            canvas.Fill(14, 14, 4, 9, new Color(205, 195, 155));
        });
        Add(device, "factory", 32, 32, canvas =>
        {
            canvas.Fill(2, 12, 28, 18, new Color(55, 65, 68));
            canvas.Polygon(
                [(3, 13), (10, 7), (15, 13), (21, 7), (29, 13)],
                new Color(130, 85, 65));
            canvas.Fill(6, 17, 7, 12, new Color(75, 95, 105));
            canvas.Fill(18, 17, 8, 7, new Color(65, 110, 135));
            canvas.Fill(23, 2, 5, 11, new Color(90, 95, 90));
            canvas.Fill(22, 1, 7, 2, new Color(175, 145, 95));
        });
        Add(device, "barracks", 32, 32, canvas =>
        {
            canvas.Fill(3, 10, 26, 19, new Color(55, 65, 66));
            canvas.Fill(5, 7, 22, 7, new Color(130, 140, 135));
            canvas.Fill(7, 16, 18, 12, new Color(95, 115, 110));
            canvas.Fill(13, 19, 6, 10, new Color(50, 60, 60));
            canvas.Fill(6, 15, 20, 2, new Color(195, 180, 130));
        });
        Add(device, "airfield", 32, 32, canvas =>
        {
            canvas.Fill(2, 4, 28, 24, new Color(55, 62, 65));
            canvas.Fill(4, 6, 24, 20, new Color(82, 90, 90));
            canvas.Line(16, 7, 16, 25, new Color(215, 205, 165));
            canvas.Line(7, 16, 25, 16, new Color(215, 205, 165));
            canvas.Fill(12, 11, 8, 10, new Color(65, 100, 120));
        });
        Add(device, "sam", 24, 24, canvas =>
        {
            canvas.Fill(3, 15, 18, 6, new Color(65, 72, 65));
            canvas.Fill(6, 10, 12, 6, new Color(125, 140, 120));
            canvas.Line(10, 12, 20, 4, new Color(190, 195, 175));
            canvas.Line(12, 14, 21, 6, new Color(190, 195, 175));
            canvas.Fill(3, 21, 5, 2, new Color(40, 45, 45));
            canvas.Fill(17, 21, 5, 2, new Color(40, 45, 45));
        });
        Add(device, "pillbox", 24, 24, canvas =>
        {
            canvas.Fill(2, 8, 20, 13, new Color(55, 65, 62));
            canvas.Fill(5, 5, 14, 11, new Color(125, 135, 120));
            canvas.Fill(8, 9, 8, 3, new Color(40, 45, 45));
            canvas.Fill(15, 10, 8, 2, new Color(45, 50, 48));
            canvas.Fill(3, 19, 18, 3, new Color(40, 45, 45));
        });
        Add(device, "rubble", 32, 24, canvas =>
        {
            canvas.Fill(2, 14, 28, 8, new Color(55, 53, 49));
            canvas.Polygon(
                [(4, 16), (8, 8), (13, 14), (18, 5), (24, 14), (29, 12), (28, 21), (3, 21)],
                new Color(105, 97, 82));
            canvas.Fill(8, 17, 4, 3, new Color(150, 85, 50));
            canvas.Fill(20, 14, 5, 4, new Color(75, 72, 65));
        });
        Add(device, "streetlight", 16, 32, canvas =>
        {
            canvas.Fill(7, 7, 2, 24, new Color(73, 78, 77));
            canvas.Fill(4, 5, 8, 3, new Color(125, 129, 116));
            canvas.Fill(5, 3, 6, 3, new Color(245, 220, 137));
            canvas.Fill(5, 30, 7, 2, new Color(48, 52, 50));
        });
        Add(device, "container", 32, 24, canvas =>
        {
            canvas.Fill(2, 3, 28, 19, new Color(55, 81, 87));
            canvas.Fill(4, 5, 24, 15, new Color(120, 139, 128));
            for (var x = 7; x < 28; x += 5)
            {
                canvas.Line(x, 6, x, 19, new Color(70, 88, 85));
            }
            canvas.Fill(4, 3, 24, 2, new Color(170, 151, 96));
            canvas.Fill(4, 21, 24, 2, new Color(50, 56, 55));
        });
        Add(device, "pool", 32, 24, canvas =>
        {
            canvas.Fill(2, 4, 28, 17, new Color(198, 185, 143));
            canvas.Fill(5, 7, 22, 11, new Color(53, 134, 163));
            canvas.Line(7, 9, 24, 9, new Color(102, 194, 198));
            canvas.Line(8, 15, 21, 15, new Color(83, 171, 190));
            canvas.Fill(2, 20, 28, 3, new Color(78, 74, 62));
        });
        Add(device, "schoolbus", 32, 20, canvas =>
        {
            canvas.Fill(2, 4, 28, 13, new Color(47, 51, 49));
            canvas.Fill(4, 3, 23, 12, new Color(216, 173, 54));
            canvas.Fill(7, 5, 4, 5, new Color(66, 116, 138));
            canvas.Fill(13, 5, 4, 5, new Color(66, 116, 138));
            canvas.Fill(19, 5, 4, 5, new Color(66, 116, 138));
            canvas.Fill(25, 6, 2, 6, new Color(73, 119, 134));
            canvas.Fill(5, 15, 5, 4, new Color(39, 43, 42));
            canvas.Fill(22, 15, 5, 4, new Color(39, 43, 42));
        });
        Add(device, "fence", 32, 18, canvas =>
        {
            canvas.Fill(1, 13, 30, 3, new Color(105, 88, 66));
            for (var x = 3; x < 30; x += 6)
            {
                canvas.Fill(x, 4, 3, 11, new Color(191, 181, 145));
                canvas.Polygon(
                    [(x, 5), (x + 1, 1), (x + 3, 5)],
                    new Color(218, 207, 165));
            }
        });
        Add(device, "boulder", 24, 20, canvas =>
        {
            canvas.Polygon(
                [(2, 17), (4, 9), (9, 6), (12, 2), (19, 5), (22, 13), (20, 18)],
                new Color(78, 78, 72));
            canvas.Polygon(
                [(5, 14), (8, 8), (12, 5), (16, 7), (19, 14)],
                new Color(125, 126, 111));
            canvas.Line(8, 9, 11, 6, new Color(167, 162, 137));
        });
        Add(device, "bridge", 32, 24, canvas =>
        {
            canvas.Fill(2, 6, 28, 14, new Color(104, 78, 52));
            canvas.Fill(5, 8, 22, 10, new Color(166, 124, 76));
            for (var x = 7; x < 29; x += 5)
            {
                canvas.Line(x, 8, x, 18, new Color(93, 73, 51));
            }
            canvas.Fill(2, 18, 28, 3, new Color(65, 60, 53));
        });
        Add(device, "landing", 32, 32, canvas =>
        {
            canvas.Fill(2, 2, 28, 28, new Color(99, 105, 104));
            canvas.Fill(5, 5, 22, 22, new Color(73, 81, 83));
            canvas.Line(16, 7, 16, 25, new Color(108, 198, 205));
            canvas.Line(7, 16, 25, 16, new Color(108, 198, 205));
            canvas.Fill(12, 12, 8, 8, new Color(193, 179, 122));
        });
    }

    private void AddFlags(GraphicsDevice device)
    {
        Add(device, "flag_default", 32, 20, canvas =>
        {
            canvas.Fill(0, 0, 32, 20, new Color(40, 55, 66));
            canvas.Fill(0, 8, 32, 4, new Color(220, 205, 155));
        });
        Add(device, "flag_usa", 32, 20, canvas =>
        {
            canvas.Fill(0, 0, 32, 20, new Color(235, 235, 225));
            for (var y = 0; y < 20; y += 3)
            {
                canvas.Fill(0, y, 32, Math.Min(2, 20 - y), new Color(180, 45, 50));
            }

            canvas.Fill(0, 0, 14, 11, new Color(35, 55, 100));
            for (var y = 2; y < 10; y += 4)
            {
                for (var x = 2; x < 13; x += 4)
                {
                    canvas.Fill(x, y, 1, 1, Color.White);
                }
            }
        });
        Add(device, "flag_uk", 32, 20, canvas =>
        {
            canvas.Fill(0, 0, 32, 20, new Color(30, 48, 95));
            canvas.Line(0, 0, 31, 19, Color.White);
            canvas.Line(0, 19, 31, 0, Color.White);
            canvas.Fill(0, 7, 32, 6, Color.White);
            canvas.Fill(13, 0, 6, 20, Color.White);
            canvas.Line(0, 0, 31, 19, new Color(190, 45, 55));
            canvas.Line(0, 19, 31, 0, new Color(190, 45, 55));
            canvas.Fill(0, 9, 32, 2, new Color(190, 45, 55));
            canvas.Fill(15, 0, 2, 20, new Color(190, 45, 55));
        });
        Add(device, "flag_france", 32, 20, canvas =>
        {
            canvas.Fill(0, 0, 11, 20, new Color(40, 75, 150));
            canvas.Fill(11, 0, 10, 20, Color.White);
            canvas.Fill(21, 0, 11, 20, new Color(195, 55, 60));
        });
        Add(device, "flag_germany", 32, 20, canvas =>
        {
            canvas.Fill(0, 0, 32, 7, new Color(35, 37, 40));
            canvas.Fill(0, 7, 32, 7, new Color(180, 45, 50));
            canvas.Fill(0, 14, 32, 6, new Color(220, 180, 70));
        });
        Add(device, "flag_japan", 32, 20, canvas =>
        {
            canvas.Fill(0, 0, 32, 20, new Color(240, 240, 230));
            canvas.FillCircle(16, 10, 6, new Color(185, 45, 55));
        });
        Add(device, "flag_canada", 32, 20, canvas =>
        {
            canvas.Fill(0, 0, 7, 20, new Color(190, 45, 55));
            canvas.Fill(7, 0, 18, 20, Color.White);
            canvas.Fill(25, 0, 7, 20, new Color(190, 45, 55));
            canvas.Polygon(
                [(16, 3), (18, 8), (22, 6), (20, 11), (23, 12), (18, 13), (19, 17), (16, 15), (13, 17), (14, 13), (9, 12), (12, 10), (10, 7), (14, 8)],
                new Color(190, 45, 55));
        });
        Add(device, "flag_russia", 32, 20, canvas =>
        {
            canvas.Fill(0, 0, 32, 7, Color.White);
            canvas.Fill(0, 7, 32, 7, new Color(55, 85, 165));
            canvas.Fill(0, 14, 32, 6, new Color(190, 50, 55));
        });
        Add(device, "flag_china", 32, 20, canvas =>
        {
            canvas.Fill(0, 0, 32, 20, new Color(175, 40, 45));
            canvas.Fill(4, 4, 4, 4, new Color(245, 205, 75));
            canvas.Fill(12, 2, 2, 2, new Color(245, 205, 75));
            canvas.Fill(15, 6, 2, 2, new Color(245, 205, 75));
            canvas.Fill(14, 11, 2, 2, new Color(245, 205, 75));
            canvas.Fill(11, 15, 2, 2, new Color(245, 205, 75));
        });
        Add(device, "flag_iran", 32, 20, canvas =>
        {
            canvas.Fill(0, 0, 32, 7, new Color(40, 115, 75));
            canvas.Fill(0, 7, 32, 6, new Color(240, 235, 215));
            canvas.Fill(0, 13, 32, 7, new Color(185, 45, 55));
            canvas.Fill(15, 8, 2, 4, new Color(175, 45, 55));
            canvas.Fill(14, 9, 4, 2, new Color(175, 45, 55));
        });
        Add(device, "flag_north_korea", 32, 20, canvas =>
        {
            canvas.Fill(0, 0, 32, 20, new Color(40, 70, 135));
            canvas.Fill(0, 3, 32, 2, Color.White);
            canvas.Fill(0, 5, 32, 10, new Color(175, 40, 50));
            canvas.Fill(0, 15, 32, 2, Color.White);
            canvas.FillCircle(9, 10, 4, Color.White);
            canvas.Fill(8, 8, 2, 4, new Color(175, 40, 50));
        });
        Add(device, "flag_belarus", 32, 20, canvas =>
        {
            canvas.Fill(0, 0, 32, 13, new Color(175, 45, 50));
            canvas.Fill(0, 13, 32, 7, new Color(45, 110, 75));
            canvas.Fill(0, 0, 6, 20, Color.White);
            for (var y = 1; y < 20; y += 4)
            {
                canvas.Fill(2, y, 2, 2, new Color(175, 45, 50));
            }
        });
    }

    private void Add(
        GraphicsDevice device,
        string key,
        int width,
        int height,
        Action<PixelCanvas> draw)
    {
        var canvas = new PixelCanvas(width, height);
        draw(canvas);
        var texture = new Texture2D(device, width, height);
        texture.SetData(canvas.Pixels);
        _sprites.Add(key, texture);
    }

    private static Texture2D CreateWheel(GraphicsDevice device, int segmentCount, int radius, bool roulette)
    {
        var diameter = radius * 2;
        var canvas = new PixelCanvas(diameter, diameter);
        var prizeColors = new[]
        {
            new Color(62, 128, 82), new Color(62, 128, 82), new Color(199, 157, 60),
            new Color(61, 110, 150), new Color(61, 110, 150), new Color(67, 142, 155),
            new Color(67, 142, 155), new Color(174, 137, 68), new Color(174, 137, 68),
            new Color(143, 56, 55), new Color(143, 56, 55), new Color(143, 56, 55)
        };

        for (var y = 0; y < diameter; y++)
        {
            for (var x = 0; x < diameter; x++)
            {
                var dx = x - radius;
                var dy = y - radius;
                var distance = Math.Sqrt(dx * dx + dy * dy);
                if (distance > radius - 2)
                {
                    canvas.Set(x, y, new Color(193, 159, 87));
                    continue;
                }

                if (distance < radius * 0.22)
                {
                    canvas.Set(x, y, new Color(210, 185, 115));
                    continue;
                }

                var angle = (Math.Atan2(dy, dx) + Math.Tau) % Math.Tau;
                var segment = (int)(angle / Math.Tau * segmentCount);
                var positionInSegment = angle / Math.Tau * segmentCount - segment;
                if (positionInSegment < 0.035 || positionInSegment > 0.965)
                {
                    canvas.Set(x, y, new Color(42, 42, 38));
                }
                else if (roulette)
                {
                    var number = EuropeanRouletteOrder[segment];
                    var color = number == 0
                        ? new Color(39, 130, 76)
                        : RedRouletteNumbers.Contains(number)
                            ? new Color(175, 43, 48)
                            : new Color(30, 34, 36);
                    canvas.Set(x, y, color);
                }
                else
                {
                    canvas.Set(x, y, prizeColors[segment]);
                }
            }
        }

        var texture = new Texture2D(device, diameter, diameter);
        texture.SetData(canvas.Pixels);
        return texture;
    }

    public void Dispose()
    {
        foreach (var sprite in _sprites.Values)
        {
            sprite.Dispose();
        }

        RouletteWheel.Dispose();
        PrizeWheel.Dispose();
    }

    private sealed class PixelCanvas(int width, int height)
    {
        public Color[] Pixels { get; } = new Color[width * height];

        public void Set(int x, int y, Color color)
        {
            if (x >= 0 && y >= 0 && x < width && y < height)
            {
                Pixels[y * width + x] = color;
            }
        }

        public void Fill(int x, int y, int fillWidth, int fillHeight, Color color)
        {
            for (var py = y; py < y + fillHeight; py++)
            {
                for (var px = x; px < x + fillWidth; px++)
                {
                    Set(px, py, color);
                }
            }
        }

        public void Line(int x1, int y1, int x2, int y2, Color color)
        {
            var steps = Math.Max(Math.Abs(x2 - x1), Math.Abs(y2 - y1));
            for (var step = 0; step <= steps; step++)
            {
                var progress = steps == 0 ? 0 : step / (float)steps;
                Set(
                    (int)MathF.Round(x1 + (x2 - x1) * progress),
                    (int)MathF.Round(y1 + (y2 - y1) * progress),
                    color);
            }
        }

        public void Polygon((int X, int Y)[] points, Color color)
        {
            var minY = points.Min(point => point.Y);
            var maxY = points.Max(point => point.Y);
            for (var y = minY; y <= maxY; y++)
            {
                var intersections = new List<int>();
                for (var index = 0; index < points.Length; index++)
                {
                    var first = points[index];
                    var second = points[(index + 1) % points.Length];
                    if ((first.Y <= y && second.Y > y) || (second.Y <= y && first.Y > y))
                    {
                        intersections.Add(first.X + (y - first.Y) * (second.X - first.X) / (second.Y - first.Y));
                    }
                }

                intersections.Sort();
                for (var index = 0; index + 1 < intersections.Count; index += 2)
                {
                    Fill(intersections[index], y, intersections[index + 1] - intersections[index] + 1, 1, color);
                }
            }
        }

        public void FillCircle(int centerX, int centerY, int radius, Color color)
        {
            for (var y = centerY - radius; y <= centerY + radius; y++)
            {
                for (var x = centerX - radius; x <= centerX + radius; x++)
                {
                    if ((x - centerX) * (x - centerX) + (y - centerY) * (y - centerY) <= radius * radius)
                    {
                        Set(x, y, color);
                    }
                }
            }
        }
    }
}
