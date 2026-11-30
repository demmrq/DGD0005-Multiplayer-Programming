using System.Collections.Generic;
using UnityEngine;

public static class PixelFont
{
    public const string Charset = " ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.:-/!?'()<>+@#,_=%*";
    public const int Columns = 16;
    public const int CellWidth = 6;
    public const int CellHeight = 8;

    private static readonly Dictionary<Texture2D, Sprite[]> cache = new Dictionary<Texture2D, Sprite[]>();

    public static Sprite Get(Texture2D atlas, char c)
    {
        if (atlas == null)
            return null;
        Sprite[] sprites;
        if (!cache.TryGetValue(atlas, out sprites) || sprites == null)
        {
            sprites = new Sprite[Charset.Length];
            cache[atlas] = sprites;
        }
        int index = Charset.IndexOf(char.ToUpperInvariant(c));
        if (index < 0)
            index = Charset.IndexOf('?');
        if (sprites[index] == null)
        {
            int col = index % Columns;
            int row = index / Columns;
            Rect rect = new Rect(col * CellWidth, atlas.height - (row + 1) * CellHeight, CellWidth, CellHeight);
            sprites[index] = Sprite.Create(atlas, rect, Vector2.zero, 100f, 0, SpriteMeshType.FullRect);
            sprites[index].name = "Glyph" + index;
        }
        return sprites[index];
    }

    public static float LineWidth(string line, int pixelSize)
    {
        if (string.IsNullOrEmpty(line))
            return 0f;
        return line.Length * CellWidth * pixelSize - pixelSize;
    }
}
