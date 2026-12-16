using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace WarSimBettor.Game.UI;

internal static class BitmapFont
{
    private static readonly IReadOnlyDictionary<char, byte[]> Glyphs = new Dictionary<char, byte[]>
    {
        ['A'] = [2, 5, 7, 5, 5], ['B'] = [6, 5, 6, 5, 6], ['C'] = [3, 4, 4, 4, 3],
        ['D'] = [6, 5, 5, 5, 6], ['E'] = [7, 4, 6, 4, 7], ['F'] = [7, 4, 6, 4, 4],
        ['G'] = [3, 4, 5, 5, 3], ['H'] = [5, 5, 7, 5, 5], ['I'] = [7, 2, 2, 2, 7],
        ['J'] = [1, 1, 1, 5, 2], ['K'] = [5, 5, 6, 5, 5], ['L'] = [4, 4, 4, 4, 7],
        ['M'] = [5, 7, 7, 5, 5], ['N'] = [5, 7, 7, 7, 5], ['O'] = [2, 5, 5, 5, 2],
        ['P'] = [6, 5, 6, 4, 4], ['Q'] = [2, 5, 5, 7, 3], ['R'] = [6, 5, 6, 5, 5],
        ['S'] = [3, 4, 2, 1, 6], ['T'] = [7, 2, 2, 2, 2], ['U'] = [5, 5, 5, 5, 7],
        ['V'] = [5, 5, 5, 5, 2], ['W'] = [5, 5, 7, 7, 5], ['X'] = [5, 5, 2, 5, 5],
        ['Y'] = [5, 5, 2, 2, 2], ['Z'] = [7, 1, 2, 4, 7],
        ['0'] = [7, 5, 5, 5, 7], ['1'] = [2, 6, 2, 2, 7], ['2'] = [6, 1, 2, 4, 7],
        ['3'] = [6, 1, 2, 1, 6], ['4'] = [5, 5, 7, 1, 1], ['5'] = [7, 4, 6, 1, 6],
        ['6'] = [3, 4, 6, 5, 2], ['7'] = [7, 1, 2, 2, 2], ['8'] = [2, 5, 2, 5, 2],
        ['9'] = [2, 5, 3, 1, 6], [':'] = [0, 2, 0, 2, 0], ['.'] = [0, 0, 0, 0, 2],
        [','] = [0, 0, 0, 2, 4], ['-'] = [0, 0, 7, 0, 0], ['+'] = [0, 2, 7, 2, 0],
        ['/'] = [1, 1, 2, 4, 4], ['%'] = [5, 1, 2, 4, 5], ['('] = [1, 2, 2, 2, 1],
        [')'] = [4, 2, 2, 2, 4], ['!'] = [2, 2, 2, 0, 2], ['?'] = [6, 1, 2, 0, 2],
        ['='] = [0, 7, 0, 7, 0]
    };

    public static void Draw(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        string text,
        int x,
        int y,
        int scale,
        Color color)
    {
        var cursorX = x;
        var cursorY = y;
        var lineHeight = 7 * scale;
        foreach (var character in text.ToUpperInvariant())
        {
            if (character == '\n')
            {
                cursorX = x;
                cursorY += lineHeight;
                continue;
            }

            if (!Glyphs.TryGetValue(character, out var rows))
            {
                cursorX += 4 * scale;
                continue;
            }

            for (var row = 0; row < rows.Length; row++)
            {
                for (var column = 0; column < 3; column++)
                {
                    if ((rows[row] & (1 << (2 - column))) == 0)
                    {
                        continue;
                    }

                    spriteBatch.Draw(
                        pixel,
                        new Rectangle(cursorX + column * scale, cursorY + row * scale, scale, scale),
                        color);
                }
            }

            cursorX += 4 * scale;
        }
    }
}
