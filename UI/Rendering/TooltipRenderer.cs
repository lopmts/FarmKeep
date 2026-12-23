using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using FarmKeep.Models;
using FarmKeep.Services;

namespace FarmKeep.UI.Rendering;

/// <summary>Renders hover tooltips for aggregated inventory items using Stardew Valley native fonts.</summary>
public static class TooltipRenderer
{
    public static void DrawItemTooltip(SpriteBatch b, StoredItem item, LocalizationService i18n)
    {
        int mouseX = Game1.getMouseX();
        int mouseY = Game1.getMouseY();

        string title = item.DisplayName;
        string meta = $"{item.CategoryDisplayName}  ·  {i18n.GetQualityName(item.Quality)}";
        string total = $"{i18n.Get("ui.total_quantity")}: {item.TotalQuantity:N0}";
        string locations = i18n.Get("ui.stored_in", new { count = item.ContainerCount });

        float width = Math.Max(
            Math.Max(Game1.smallFont.MeasureString(title).X, Game1.smallFont.MeasureString(meta).X),
            Math.Max(Game1.smallFont.MeasureString(total).X, Game1.smallFont.MeasureString(locations).X)) + 28f;
        int height = 104;

        int x = mouseX + 20;
        int y = mouseY + 20;
        if (x + width > Game1.uiViewport.Width - 12)
            x = Math.Max(12, mouseX - (int)width - 12);
        if (y + height > Game1.uiViewport.Height - 12)
            y = Math.Max(12, mouseY - height - 12);

        Rectangle box = new(x, y, (int)width, height);
        UIHelpers.DrawPanel(b, box, UITheme.Surface, UITheme.Accent, 1);

        b.DrawString(Game1.smallFont, title, new Vector2(x + 14, y + 10), UITheme.TextPrimary);
        b.DrawString(Game1.smallFont, meta, new Vector2(x + 14, y + 32), UITheme.TextMuted);
        b.DrawString(Game1.smallFont, total, new Vector2(x + 14, y + 54), UITheme.Accent);
        b.DrawString(Game1.smallFont, locations, new Vector2(x + 14, y + 74), UITheme.TextSecondary);
    }
}
