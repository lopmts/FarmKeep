using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using FarmKeep.Models;
using FarmKeep.Services;
using FarmKeep.UI.Rendering;

namespace FarmKeep.UI.Components;

/// <summary>Right-hand item details panel showing storage locations and quick transfer actions.</summary>
public sealed class ItemDetailsPanel
{
    private readonly LocalizationService _i18n;
    private Rectangle _moveOneBtn;
    private Rectangle _moveStackBtn;
    private Rectangle _moveAllBtn;
    private Rectangle _cycleDestBtn;
    private string? _selectedSourceId;
    private string? _selectedDestId;

    public Rectangle Bounds { get; private set; }

    public ItemDetailsPanel(LocalizationService i18n)
    {
        this._i18n = i18n;
    }

    public void UpdateLayout(Rectangle bounds)
    {
        this.Bounds = bounds;
        int innerW = bounds.Width - 28;
        int btnY = bounds.Bottom - 138;

        this._cycleDestBtn = new Rectangle(bounds.X + 14, btnY, innerW, 32);
        this._moveOneBtn = new Rectangle(bounds.X + 14, btnY + 42, (innerW - 8) / 2, 34);
        this._moveStackBtn = new Rectangle(bounds.X + 14 + (innerW - 8) / 2 + 8, btnY + 42, (innerW - 8) / 2, 34);
        this._moveAllBtn = new Rectangle(bounds.X + 14, btnY + 86, innerW, 36);
    }

    public (string Action, string SourceId, string DestId, int Quantity)? HandleClick(
        int x,
        int y,
        StoredItem? item,
        IReadOnlyList<StorageContainer> allContainers)
    {
        if (item is null || item.Locations.Count == 0 || allContainers.Count < 2)
            return null;

        this.EnsureValidSelection(item, allContainers);
        if (this._selectedSourceId is null || this._selectedDestId is null)
            return null;

        if (this._cycleDestBtn.Contains(x, y))
        {
            var candidates = allContainers.Where(c => c.StableId != this._selectedSourceId).ToList();
            if (candidates.Count > 0)
            {
                int idx = candidates.FindIndex(c => c.StableId == this._selectedDestId);
                this._selectedDestId = candidates[(idx + 1) % candidates.Count].StableId;
            }
            return null;
        }

        int sourceQty = item.Locations.FirstOrDefault(l => l.ContainerId == this._selectedSourceId)?.Quantity ?? 0;
        if (sourceQty <= 0)
            return null;

        if (this._moveOneBtn.Contains(x, y))
            return ("transfer", this._selectedSourceId, this._selectedDestId, 1);

        if (this._moveStackBtn.Contains(x, y))
            return ("transfer", this._selectedSourceId, this._selectedDestId, Math.Min(sourceQty, item.SampleItem.maximumStackSize()));

        if (this._moveAllBtn.Contains(x, y))
            return ("transfer", this._selectedSourceId, this._selectedDestId, sourceQty);

        return null;
    }

    public void Draw(SpriteBatch b, StoredItem? item, IReadOnlyList<StorageContainer> allContainers)
    {
        UIHelpers.DrawPanel(b, this.Bounds, UITheme.Surface, UITheme.BorderSubtle, 1);

        if (item is null)
        {
            string prompt = UIHelpers.Truncate(Game1.smallFont, this._i18n.Get("ui.select_item_prompt"), this.Bounds.Width - 32);
            b.DrawString(Game1.smallFont, prompt, new Vector2(this.Bounds.X + 16, this.Bounds.Y + 24), UITheme.TextMuted);
            return;
        }

        this.EnsureValidSelection(item, allContainers);

        item.SampleItem.drawInMenu(b, new Vector2(this.Bounds.X + 14, this.Bounds.Y + 14), 0.9f, 1f, 0.86f, StackDrawType.Hide, Color.White, false);
        string title = UIHelpers.Truncate(Game1.smallFont, item.DisplayName, this.Bounds.Width - 96);
        b.DrawString(Game1.smallFont, title, new Vector2(this.Bounds.X + 82, this.Bounds.Y + 20), UITheme.TextPrimary);
        b.DrawString(Game1.smallFont, $"{item.CategoryDisplayName}  ·  {this._i18n.GetQualityName(item.Quality)}", new Vector2(this.Bounds.X + 82, this.Bounds.Y + 44), UITheme.TextMuted);
        b.DrawString(Game1.smallFont, $"{this._i18n.Get("ui.total_quantity")}: {item.TotalQuantity:N0}", new Vector2(this.Bounds.X + 16, this.Bounds.Y + 86), UITheme.Accent);

        int y = this.Bounds.Y + 118;
        b.DrawString(Game1.smallFont, this._i18n.Get("ui.storage_location"), new Vector2(this.Bounds.X + 16, y), UITheme.TextSecondary);
        y += 24;

        foreach (ItemLocation loc in item.Locations.Take(6))
        {
            if (y + 42 > this._cycleDestBtn.Y - 12)
                break;

            string line = UIHelpers.Truncate(Game1.smallFont, $"{loc.ContainerName} — {loc.Quantity:N0}", this.Bounds.Width - 32);
            string sub = UIHelpers.Truncate(Game1.smallFont, $"{loc.LocationDisplayName} ({loc.TileLocation.X}, {loc.TileLocation.Y})", this.Bounds.Width - 32);
            b.DrawString(Game1.smallFont, line, new Vector2(this.Bounds.X + 16, y), UITheme.TextPrimary);
            b.DrawString(Game1.smallFont, sub, new Vector2(this.Bounds.X + 16, y + 18), UITheme.TextMuted);
            y += 44;
        }

        int mx = Game1.getMouseX();
        int my = Game1.getMouseY();
        string destName = allContainers.FirstOrDefault(c => c.StableId == this._selectedDestId)?.DisplayName ?? "-";

        UIHelpers.DrawButton(b, this._cycleDestBtn, $"→ {destName}", this._cycleDestBtn.Contains(mx, my));
        UIHelpers.DrawButton(b, this._moveOneBtn, this._i18n.Get("ui.transfer_one"), this._moveOneBtn.Contains(mx, my));
        UIHelpers.DrawButton(b, this._moveStackBtn, this._i18n.Get("ui.transfer_stack"), this._moveStackBtn.Contains(mx, my));
        UIHelpers.DrawButton(b, this._moveAllBtn, this._i18n.Get("ui.move_all"), this._moveAllBtn.Contains(mx, my), isPrimary: true);
    }

    private void EnsureValidSelection(StoredItem item, IReadOnlyList<StorageContainer> allContainers)
    {
        if (this._selectedSourceId is null || item.Locations.All(l => l.ContainerId != this._selectedSourceId))
            this._selectedSourceId = item.Locations.FirstOrDefault()?.ContainerId;

        if (this._selectedDestId is null || this._selectedDestId == this._selectedSourceId || allContainers.All(c => c.StableId != this._selectedDestId))
            this._selectedDestId = allContainers.FirstOrDefault(c => c.StableId != this._selectedSourceId)?.StableId;
    }
}
