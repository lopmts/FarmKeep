using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using FarmKeep.Models;
using FarmKeep.Services;
using FarmKeep.UI.Rendering;

namespace FarmKeep.UI.Components;

/// <summary>Grade de itens arredondada dentro de painel único.</summary>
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

        int innerPad = 12;
        int innerW = Math.Max(UITheme.SlotSize, bounds.Width - innerPad * 2);
        int cols = Math.Max(1, (innerW + UITheme.SlotGap) / (UITheme.SlotSize + UITheme.SlotGap));

        // Centraliza horizontalmente as colunas dentro do painel
        int totalRowW = cols * UITheme.SlotSize + (cols - 1) * UITheme.SlotGap;
        int startX = bounds.X + Math.Max(innerPad, (bounds.Width - totalRowW) / 2);

        for (int i = 0; i < pageItems.Count; i++)
        {
            int col = i % cols;
            int row = i / cols;
            int x = startX + col * (UITheme.SlotSize + UITheme.SlotGap);
            int y = bounds.Y + innerPad + row * (UITheme.SlotSize + UITheme.SlotGap);
            if (y + UITheme.SlotSize > bounds.Bottom - innerPad)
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
                new Vector2(this.Bounds.X + (this.Bounds.Width - size.X) / 2f, this.Bounds.Y + 60),
                UITheme.TextMuted);
            return;
        }

        foreach (var cell in this._cells)
        {
            bool selected = cell.Item.GroupKey == selectedGroupKey;
            bool hovered = cell.Bounds.Contains(mouseX, mouseY);
            if (hovered)
                this.HoveredItem = cell.Item;

            Color bg = selected ? UITheme.SurfaceSelected : hovered ? UITheme.SurfaceHover : UITheme.SurfaceSlot;
            Color border = selected ? UITheme.Accent : hovered ? new Color(164, 124, 76) : UITheme.BorderSubtle;
            UIHelpers.DrawRoundedPanel(b, cell.Bounds, bg, border, UITheme.RadiusSlot, selected ? 2 : 1);

            if (showIcons)
            {
                Vector2 iconPos = new(
                    cell.Bounds.Center.X - 32f,
                    cell.Bounds.Center.Y - 32f - 2f);
                cell.Item.SampleItem.drawInMenu(b, iconPos, 0.84f, 1f, 0.86f, StackDrawType.Hide, Color.White, false);
            }

            if (cell.Item.Quality > 0)
            {
                Rectangle qDot = new(cell.Bounds.X + 8, cell.Bounds.Y + 8, 9, 9);
                UIHelpers.DrawRoundedPanel(b, qDot, UIHelpers.QualityColor(cell.Item.Quality), Color.Black * 0.6f, 4, 1);
            }

            if (showTotalQuantity)
            {
                string qty = cell.Item.TotalQuantity >= 10000
                    ? $"{cell.Item.TotalQuantity / 1000f:0.#}k"
                    : cell.Item.TotalQuantity.ToString();
                Vector2 qtySize = Game1.smallFont.MeasureString(qty);
                UIHelpers.DrawShadowedString(
                    b,
                    Game1.smallFont,
                    qty,
                    new Vector2(cell.Bounds.Right - qtySize.X - 7, cell.Bounds.Bottom - qtySize.Y - 3),
                    UITheme.TextPrimary);
            }
        }
    }
}