using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace FarmKeep.UI.Rendering;

/// <summary>Low-level SpriteBatch drawing helpers using Game1.staminaRect and native Stardew fonts.</summary>
public static class UIHelpers
{
    public static void DrawPanel(SpriteBatch b, Rectangle bounds, Color fill, Color border, int borderWidth = 1)
    {
        b.Draw(Game1.staminaRect, bounds, fill);
        DrawBorder(b, bounds, border, borderWidth);
    }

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
        bool isPrimary = false)
    {
        Color bg = isPrimary
            ? (isHovered ? new Color(235, 162, 52) : UITheme.Accent)
            : isActive
                ? UITheme.AccentSoft
                : isHovered
                    ? UITheme.SurfaceHover
                    : UITheme.SurfaceElevated;

        Color border = isPrimary || isActive ? UITheme.Accent : UITheme.Border;
        Color fg = isPrimary ? new Color(26, 18, 10) : (isActive ? UITheme.Accent : UITheme.TextPrimary);

        DrawPanel(b, bounds, bg, border, 1);

        string text = Truncate(Game1.smallFont, label, bounds.Width - 16);
        Vector2 size = Game1.smallFont.MeasureString(text);
        Vector2 pos = new(
            bounds.X + (bounds.Width - size.X) / 2f,
            bounds.Y + (bounds.Height - size.Y) / 2f + 1f);
        b.DrawString(Game1.smallFont, text, pos, fg);
    }

    public static string Truncate(SpriteFont font, string text, float maxWidth)
    {
        if (string.IsNullOrEmpty(text) || font.MeasureString(text).X <= maxWidth)
            return text;

        const string ellipsis = "...";
        int len = text.Length;
        while (len > 1 && font.MeasureString(text[..len] + ellipsis).X > maxWidth)
            len--;

        return text[..len] + ellipsis;
    }

    public static Color QualityColor(int quality) => quality switch
    {
        1 => new Color(186, 200, 214),
        2 => new Color(240, 196, 62),
        4 => new Color(196, 128, 240),
        _ => UITheme.TextMuted
    };
}
