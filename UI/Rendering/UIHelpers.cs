using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace FarmKeep.UI.Rendering;

/// <summary>Helpers MonoGame com retângulos arredondados 9-slice em cache e texto sombreado.</summary>
public static class UIHelpers
{
    private static readonly Dictionary<string, Texture2D> RoundedFillCache = new();
    private static readonly Dictionary<string, Texture2D> RoundedBorderCache = new();
    private static readonly Dictionary<string, Texture2D?> ModImageCache = new(StringComparer.OrdinalIgnoreCase);

    public static Texture2D? LoadModImage(string modDirectory, string fileName)
    {
        if (ModImageCache.TryGetValue(fileName, out Texture2D? cached))
            return cached;

        try
        {
            string fullPath = Path.Combine(modDirectory, "images", fileName);
            if (!File.Exists(fullPath))
            {
                ModImageCache[fileName] = null;
                return null;
            }

            using FileStream stream = File.OpenRead(fullPath);
            Texture2D texture = Texture2D.FromStream(Game1.graphics.GraphicsDevice, stream);
            ModImageCache[fileName] = texture;
            return texture;
        }
        catch
        {
            ModImageCache[fileName] = null;
            return null;
        }
    }

    public static void DrawRoundedPanel(
        SpriteBatch b,
        Rectangle bounds,
        Color fill,
        Color border,
        int radius = 12,
        int borderWidth = 1)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
            return;

        int r = Math.Clamp(radius, 0, Math.Min(bounds.Width, bounds.Height) / 2);
        if (r == 0)
        {
            b.Draw(Game1.staminaRect, bounds, fill);
            if (borderWidth > 0)
                DrawBorder(b, bounds, border, borderWidth);
            return;
        }

        Texture2D fillTex = GetRoundedFillTexture(r);
        DrawNineSlice(b, fillTex, bounds, r, fill);

        if (borderWidth > 0)
        {
            Texture2D borderTex = GetRoundedBorderTexture(r, borderWidth);
            DrawNineSlice(b, borderTex, bounds, r + borderWidth, border);
        }
    }

    public static void DrawPanel(SpriteBatch b, Rectangle bounds, Color fill, Color border, int borderWidth = 1)
        => DrawRoundedPanel(b, bounds, fill, border, UITheme.RadiusControl, borderWidth);

    public static void DrawBorder(SpriteBatch b, Rectangle bounds, Color color, int width = 1)
    {
        b.Draw(Game1.staminaRect, new Rectangle(bounds.X, bounds.Y, bounds.Width, width), color);
        b.Draw(Game1.staminaRect, new Rectangle(bounds.X, bounds.Bottom - width, bounds.Width, width), color);
        b.Draw(Game1.staminaRect, new Rectangle(bounds.X, bounds.Y, width, bounds.Height), color);
        b.Draw(Game1.staminaRect, new Rectangle(bounds.Right - width, bounds.Y, width, bounds.Height), color);
    }

    public static void DrawButton(
        SpriteBatch b,
        Rectangle bounds,
        string label,
        bool isHovered,
        bool isActive = false,
        bool isPrimary = false,
        int radius = UITheme.RadiusControl)
    {
        Color bg = isPrimary
            ? (isHovered ? UITheme.AccentHover : UITheme.Accent)
            : isActive
                ? UITheme.AccentSoft
                : isHovered
                    ? UITheme.SurfaceHover
                    : UITheme.SurfaceElevated;

        Color border = isPrimary || isActive ? UITheme.Accent : UITheme.Border;
        Color fg = isPrimary ? UITheme.AccentDarkText : (isActive ? UITheme.Accent : UITheme.TextPrimary);

        DrawRoundedPanel(b, bounds, bg, border, radius, 1);

        float maxTextW = Math.Max(16, bounds.Width - 18);
        Vector2 rawSize = Game1.smallFont.MeasureString(label);
        float scale = rawSize.X > maxTextW ? Math.Max(0.76f, maxTextW / rawSize.X) : 1f;
        string text = rawSize.X * scale > maxTextW
            ? Truncate(Game1.smallFont, label, maxTextW / scale)
            : label;
        Vector2 finalSize = Game1.smallFont.MeasureString(text) * scale;

        Vector2 pos = new(
            bounds.X + (bounds.Width - finalSize.X) / 2f,
            bounds.Y + (bounds.Height - finalSize.Y) / 2f + 1f);
        b.DrawString(Game1.smallFont, text, pos, fg, 0f, Vector2.Zero, scale, SpriteEffects.None, 0.9f);
    }

    public static void DrawShadowedString(SpriteBatch b, SpriteFont font, string text, Vector2 position, Color color)
    {
        b.DrawString(font, text, position + new Vector2(1f, 2f), Color.Black * 0.85f);
        b.DrawString(font, text, position, color);
    }

    public static string Truncate(SpriteFont font, string text, float maxWidth)
    {
        if (string.IsNullOrEmpty(text) || maxWidth <= 0)
            return string.Empty;

        if (font.MeasureString(text).X <= maxWidth)
            return text;

        const string ellipsis = "...";
        int len = text.Length;
        while (len > 1 && font.MeasureString(text[..len] + ellipsis).X > maxWidth)
            len--;

        return text[..len] + ellipsis;
    }

    public static Color QualityColor(int quality) => quality switch
    {
        1 => new Color(201, 216, 230),
        2 => new Color(245, 202, 72),
        4 => new Color(201, 138, 245),
        _ => UITheme.TextMuted
    };

    private static Texture2D GetRoundedFillTexture(int radius)
    {
        string key = radius.ToString();
        if (RoundedFillCache.TryGetValue(key, out Texture2D? existing))
            return existing;

        int size = radius * 2 + 4;
        var tex = new Texture2D(Game1.graphics.GraphicsDevice, size, size);
        var pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = DistanceToRoundedRect(x + 0.5f, y + 0.5f, size, size, radius);
                float alpha = Math.Clamp(0.5f - dist, 0f, 1f);
                pixels[y * size + x] = Color.White * alpha;
            }
        }

        tex.SetData(pixels);
        RoundedFillCache[key] = tex;
        return tex;
    }

    private static Texture2D GetRoundedBorderTexture(int radius, int thickness)
    {
        string key = $"{radius}_{thickness}";
        if (RoundedBorderCache.TryGetValue(key, out Texture2D? existing))
            return existing;

        int corner = radius + thickness;
        int size = corner * 2 + 4;
        var tex = new Texture2D(Game1.graphics.GraphicsDevice, size, size);
        var pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float outer = DistanceToRoundedRect(x + 0.5f, y + 0.5f, size, size, radius);
                float inner = outer + thickness;
                float aOuter = Math.Clamp(0.5f - outer, 0f, 1f);
                float aInner = Math.Clamp(0.5f - inner, 0f, 1f);
                float ring = Math.Clamp(aOuter - aInner, 0f, 1f);
                pixels[y * size + x] = Color.White * ring;
            }
        }

        tex.SetData(pixels);
        RoundedBorderCache[key] = tex;
        return tex;
    }

    private static float DistanceToRoundedRect(float px, float py, float w, float h, float r)
    {
        float halfW = w / 2f;
        float halfH = h / 2f;
        float qx = Math.Abs(px - halfW) - (halfW - r);
        float qy = Math.Abs(py - halfH) - (halfH - r);
        float ox = Math.Max(qx, 0f);
        float oy = Math.Max(qy, 0f);
        return MathF.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0f) - r;
    }

    private static void DrawNineSlice(SpriteBatch b, Texture2D tex, Rectangle dst, int slice, Color color)
    {
        int s = Math.Min(slice, Math.Min(dst.Width / 2, dst.Height / 2));
        int tw = tex.Width;
        int th = tex.Height;
        int srcMidW = tw - slice * 2;
        int srcMidH = th - slice * 2;
        int dstMidW = dst.Width - s * 2;
        int dstMidH = dst.Height - s * 2;

        // Cantos
        b.Draw(tex, new Rectangle(dst.X, dst.Y, s, s), new Rectangle(0, 0, slice, slice), color);
        b.Draw(tex, new Rectangle(dst.Right - s, dst.Y, s, s), new Rectangle(tw - slice, 0, slice, slice), color);
        b.Draw(tex, new Rectangle(dst.X, dst.Bottom - s, s, s), new Rectangle(0, th - slice, slice, slice), color);
        b.Draw(tex, new Rectangle(dst.Right - s, dst.Bottom - s, s, s), new Rectangle(tw - slice, th - slice, slice, slice), color);

        // Bordas
        b.Draw(tex, new Rectangle(dst.X + s, dst.Y, dstMidW, s), new Rectangle(slice, 0, srcMidW, slice), color);
        b.Draw(tex, new Rectangle(dst.X + s, dst.Bottom - s, dstMidW, s), new Rectangle(slice, th - slice, srcMidW, slice), color);
        b.Draw(tex, new Rectangle(dst.X, dst.Y + s, s, dstMidH), new Rectangle(0, slice, slice, srcMidH), color);
        b.Draw(tex, new Rectangle(dst.Right - s, dst.Y + s, s, dstMidH), new Rectangle(tw - slice, slice, slice, srcMidH), color);

        // Centro
        b.Draw(tex, new Rectangle(dst.X + s, dst.Y + s, dstMidW, dstMidH), new Rectangle(slice, slice, srcMidW, srcMidH), color);
    }


}