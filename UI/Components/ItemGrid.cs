using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using FarmKeep.Models;
using FarmKeep.Services;
using FarmKeep.UI.Rendering;

namespace FarmKeep.UI.Components;

/// <summary>Paginated grid displaying aggregated inventory items with icons, quality markers, and total counts.</summary>
public sealed class ItemGrid
{
    private readonly LocalizationService _i18n;
    private readonly List<(StoredItem Item, Rectangle Bounds)> _cells = new();

    public Rectangle Bounds { get; private set; }
    public StoredItem? HoveredItem { get; private set; }

    public ItemGrid(LocalizationService i18n)
    {
        this._i18n = i18n;
    }

    public void UpdateLayout(Rectangle bounds, IReadOnlyList<StoredItem> pageItems)
    {
        this.Bounds = bounds;
        this._cells.Clear();

        int cols = Math.Max(1, (bounds.Width + UITheme.SlotGap) / (UITheme.SlotSize + UITheme.SlotGap));
        for (int i = 0; i < pageItems.Count; i++)
        {
            int col = i % cols;
            int row = i / cols;
            int x = bounds.X + col * (UITheme.SlotSize + UITheme.SlotGap);
            int y = bounds.Y + row * (UITheme.SlotSize + UITheme.SlotGap);
            if (y + UITheme.SlotSize > bounds.Bottom)
                break;

            this._cells.Add((pageItems[i], new Rectangle(x, y, UITheme.SlotSize, UITheme.SlotSize)));
        }
    }

    public StoredItem? HandleClick(int x, int y)
    {
        foreach (var cell in this._cells)
        {
            if (cell.Bounds.Contains(x, y))
                return cell.Item;
        }
        return null;
    }

    public void Draw(SpriteBatch b, string? selectedGroupKey, bool showIcons, bool showTotalQuantity)
    {
        this.HoveredItem = null;
        int mouseX = Game1.getMouseX();
        int mouseY = Game1.getMouseY();

        if (this._cells.Count == 0)
        {
            string emptyTitle = this._i18n.Get("ui.no_items_found");
            Vector2 size = Game1.smallFont.MeasureString(emptyTitle);
            b.DrawString(
                Game1.smallFont,
                emptyTitle,
                new Vector2(this.Bounds.X + (this.Bounds.Width - size.X) / 2f, this.Bounds.Y + 48),
                UITheme.TextMuted);
            return;
        }

        foreach (var cell in this._cells)
        {
            bool selected = cell.Item.GroupKey == selectedGroupKey;
            bool hovered = cell.Bounds.Contains(mouseX, mouseY);
            if (hovered)
                this.HoveredItem = cell.Item;

            Color bg = selected ? UITheme.AccentSoft : hovered ? UITheme.SurfaceHover : UITheme.SurfaceElevated;
            Color border = selected ? UITheme.Accent : hovered ? UITheme.Border : UITheme.BorderSubtle;
            UIHelpers.DrawPanel(b, cell.Bounds, bg, border, selected ? 2 : 1);

            if (showIcons)
            {
                Vector2 iconPos = new(cell.Bounds.X + (cell.Bounds.Width - 64) / 2f, cell.Bounds.Y + 2);
                cell.Item.SampleItem.drawInMenu(b, iconPos, 0.85f, 1f, 0.86f, StackDrawType.Hide, Color.White, false);
            }

            if (cell.Item.Quality > 0)
            {
                Rectangle qDot = new(cell.Bounds.X + 6, cell.Bounds.Y + 6, 8, 8);
                b.Draw(Game1.staminaRect, qDot, UIHelpers.QualityColor(cell.Item.Quality));
            }

            if (showTotalQuantity)
            {
                string qty = cell.Item.TotalQuantity >= 10000
                    ? $"{cell.Item.TotalQuantity / 1000f:0.#}k"
                    : cell.Item.TotalQuantity.ToString();
                Vector2 qtySize = Game1.smallFont.MeasureString(qty);
                b.DrawString(
                    Game1.smallFont,
                    qty,
                    new Vector2(cell.Bounds.Right - qtySize.X - 5, cell.Bounds.Bottom - qtySize.Y - 2),
                    UITheme.TextPrimary);
            }
        }
    }
}
