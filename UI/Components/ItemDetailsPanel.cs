using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using FarmKeep.Models;
using FarmKeep.Services;
using FarmKeep.UI.Rendering;

namespace FarmKeep.UI.Components;

/// <summary>Painel direito arredondado sem textos vazando, com linhas espaçadas e contraste corrigido.</summary>
public sealed class ItemDetailsPanel
{
    private readonly LocalizationService _i18n;
    private readonly string _modDirectory;

    private Rectangle _cycleDestBtn;
    private Rectangle _transferBtn;
    private Rectangle _moveAllBtn;
    private Rectangle _organizeBtn;
    private readonly List<(string ContainerId, Rectangle Bounds)> _locationRows = new();

    private string? _selectedSourceId;
    private string? _selectedDestId;

    public Rectangle Bounds { get; private set; }
    private Rectangle _qtyMinusBtn;
    private Rectangle _qtyPlusBtn;
    private Rectangle _qtyBox;
    private Rectangle _qtyMaxBtn;
    private Rectangle _takeBtn;

    private int _selectedQuantity = 1;
    private string? _lastItemKey;
    public ItemDetailsPanel(LocalizationService i18n, string modDirectory)
    {
        this._i18n = i18n;
        this._modDirectory = modDirectory;
    }

    public void UpdateLayout(Rectangle bounds)
    {
        this.Bounds = bounds;
        int pad = 16;
        int innerW = Math.Max(80, bounds.Width - pad * 2);
        int bottomY = bounds.Bottom - 234;

        // Linha: [ - ] [ quantidade ] [ + ] [ Máx ]
        int stepW = 36;
        int maxW = 54;
        int qtyW = Math.Max(48, innerW - stepW * 2 - maxW - 18);
        this._qtyMinusBtn = new Rectangle(bounds.X + pad, bottomY, stepW, 34);
        this._qtyBox = new Rectangle(this._qtyMinusBtn.Right + 6, bottomY, qtyW, 34);
        this._qtyPlusBtn = new Rectangle(this._qtyBox.Right + 6, bottomY, stepW, 34);
        this._qtyMaxBtn = new Rectangle(this._qtyPlusBtn.Right + 6, bottomY, maxW, 34);

        // Botão principal: Pegar para a mochila
        this._takeBtn = new Rectangle(bounds.X + pad, bottomY + 42, innerW, 40);

        // Controles existentes de transferência entre baús
        this._cycleDestBtn = new Rectangle(bounds.X + pad, bottomY + 90, innerW, 34);
        this._transferBtn = new Rectangle(bounds.X + pad, bottomY + 132, innerW, 38);
        int halfW = (innerW - 8) / 2;
        this._moveAllBtn = new Rectangle(bounds.X + pad, bottomY + 178, halfW, 36);
        this._organizeBtn = new Rectangle(bounds.X + pad + halfW + 8, bottomY + 178, halfW, 36);
    }

    public (string Action, string SourceId, string DestId, int Quantity)? HandleClick(
        int x,
        int y,
        StoredItem? item,
        IReadOnlyList<StorageContainer> allContainers)
    {


        if (item is null || item.Locations.Count == 0)
            return null;

        int sourceQty = item.Locations.FirstOrDefault(l => l.ContainerId == this._selectedSourceId)?.Quantity ?? 0;
        if (sourceQty <= 0)
            return null;

        this._selectedQuantity = Math.Clamp(this._selectedQuantity, 1, sourceQty);
        int step = Game1.oldKBState.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.LeftShift)
            || Game1.oldKBState.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.RightShift)
            ? 10
            : 1;

        if (this._qtyMinusBtn.Contains(x, y))
        {
            this._selectedQuantity = Math.Max(1, this._selectedQuantity - step);
            return null;
        }

        if (this._qtyPlusBtn.Contains(x, y))
        {
            this._selectedQuantity = Math.Min(sourceQty, this._selectedQuantity + step);
            return null;
        }

        if (this._qtyMaxBtn.Contains(x, y))
        {
            this._selectedQuantity = sourceQty;
            return null;
        }

        if (_selectedSourceId is null)
            return null;

        if (_takeBtn.Contains(x, y))
            return ("take", _selectedSourceId, string.Empty, _selectedQuantity);

        this.EnsureValidSelection(item, allContainers);
        if (this._selectedSourceId is null)
            return null;

        foreach (var row in this._locationRows)
        {
            if (row.Bounds.Contains(x, y))
            {
                this._selectedSourceId = row.ContainerId;
                return null;
            }
        }

        if (this._organizeBtn.Contains(x, y))
            return ("organize", this._selectedSourceId, this._selectedSourceId, 0);

        if (allContainers.Count < 2 || this._selectedDestId is null)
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

        if (sourceQty <= 0)
            return null;

        if (this._transferBtn.Contains(x, y))
            return ("transfer", this._selectedSourceId, this._selectedDestId, Math.Min(sourceQty, item.SampleItem.maximumStackSize()));

        if (this._moveAllBtn.Contains(x, y))
            return ("transfer", this._selectedSourceId, this._selectedDestId, sourceQty);

        return null;
    }

    public void Draw(SpriteBatch b, StoredItem? item, IReadOnlyList<StorageContainer> allContainers)
    {
        UIHelpers.DrawRoundedPanel(b, this.Bounds, UITheme.Surface, UITheme.Border, UITheme.RadiusPanel, 1);
        this._locationRows.Clear();


        if (item is null)
        {
            Texture2D? chest = UIHelpers.LoadModImage(this._modDirectory, "Big_Chest.png");
            if (chest is not null)
                b.Draw(chest, new Rectangle(this.Bounds.Center.X - 28, this.Bounds.Y + 48, 56, 56), Color.White * 0.75f);

            string wrapped = Game1.parseText(this._i18n.Get("ui.select_item_prompt"), Game1.smallFont, Math.Max(80, this.Bounds.Width - 40));
            Vector2 wSize = Game1.smallFont.MeasureString(wrapped);
            b.DrawString(
                Game1.smallFont,
                wrapped,
                new Vector2(this.Bounds.X + (this.Bounds.Width - wSize.X) / 2f, this.Bounds.Y + 124),
                UITheme.TextMuted);
            return;
        }

        this.EnsureValidSelection(item, allContainers);

        int pad = 16;
        int innerW = Math.Max(80, this.Bounds.Width - pad * 2);

        // Cabeçalho com sprite perfeitamente centralizado


        Rectangle iconBox = new(this.Bounds.X + pad, this.Bounds.Y + pad, 64, 64);
        UIHelpers.DrawRoundedPanel(b, iconBox, UITheme.SurfaceElevated, UITheme.Border, 14, 1);
        item.SampleItem.drawInMenu(b, new Vector2(iconBox.Center.X - 32f, iconBox.Center.Y - 32f), 0.85f, 1f, 0.86f, StackDrawType.Hide, Color.White, false);



        float textX = iconBox.Right + 12;
        float maxHeaderW = Math.Max(40, this.Bounds.Right - pad - textX);

        DrawFittedText(b, item.DisplayName, new Vector2(textX, iconBox.Y + 8), maxHeaderW, UITheme.TextPrimary, 1f);
        string metaText = $"{item.CategoryDisplayName} · {this._i18n.GetQualityName(item.Quality)}";
        DrawFittedText(b, metaText, new Vector2(textX, iconBox.Y + 34), maxHeaderW, UITheme.Accent, 0.86f);

        // Card de Quantidade Total mais alto (62px) e com auto-escala
        Rectangle totalBox = new(this.Bounds.X + pad, iconBox.Bottom + 14, innerW, 62);
        UIHelpers.DrawRoundedPanel(b, totalBox, UITheme.SurfaceElevated, UITheme.BorderSubtle, UITheme.RadiusControl, 1);

        Texture2D? chestIcon = UIHelpers.LoadModImage(this._modDirectory, "Big_Chest.png");
        if (chestIcon is not null)
            b.Draw(chestIcon, new Rectangle(totalBox.X + 12, totalBox.Y + 17, 28, 28), Color.White);

        int qtyTextX = totalBox.X + (chestIcon is not null ? 50 : 12);
        float maxQtyLabelW = Math.Max(40, totalBox.Right - 10 - qtyTextX);
        DrawFittedText(b, this._i18n.Get("ui.total_quantity"), new Vector2(qtyTextX, totalBox.Y + 8), maxQtyLabelW, UITheme.TextSecondary, 0.88f);
        UIHelpers.DrawShadowedString(b, Game1.smallFont, item.TotalQuantity.ToString("N0"), new Vector2(qtyTextX, totalBox.Y + 30), UITheme.TextPrimary);

        // Título da lista de recipientes com limite de largura
        int y = totalBox.Bottom + 14;
        DrawFittedText(
            b,
            this._i18n.Get("ui.stored_in", new { count = item.ContainerCount }),
            new Vector2(this.Bounds.X + pad, y),
            innerW,
            UITheme.TextSecondary,
            0.9f);
        y += 28;

        // Linhas de recipientes com mais altura (54px) e cor de fundo corrigida
        foreach (ItemLocation loc in item.Locations.Take(6))
        {
            if (y + 54 > this._cycleDestBtn.Y - 12)
                break;

            bool isSource = loc.ContainerId == this._selectedSourceId;
            Rectangle row = new(this.Bounds.X + pad, y, innerW, 54);
            this._locationRows.Add((loc.ContainerId, row));

            UIHelpers.DrawRoundedPanel(
                b,
                row,
                isSource ? UITheme.AccentSoft : UITheme.SurfaceElevated,
                isSource ? UITheme.Accent : UITheme.BorderSubtle,
                10,
                1);

            string qtyText = loc.Quantity.ToString("N0");
            float qtyW = Game1.smallFont.MeasureString(qtyText).X;
            float maxNameW = Math.Max(40, row.Width - qtyW - 30);

            DrawFittedText(b, loc.ContainerName, new Vector2(row.X + 10, row.Y + 6), maxNameW, isSource ? UITheme.Accent : UITheme.TextPrimary, 0.9f);
            b.DrawString(Game1.smallFont, qtyText, new Vector2(row.Right - qtyW - 10, row.Y + 6), UITheme.TextPrimary);

            string sub = $"{loc.LocationDisplayName} ({loc.TileLocation.X}, {loc.TileLocation.Y})";
            DrawFittedText(b, sub, new Vector2(row.X + 10, row.Y + 29), row.Width - 20, UITheme.TextSecondary, 0.82f);

            y += 60;
        }

        int mx = Game1.getMouseX();
        int my = Game1.getMouseY();
        string destName = allContainers.FirstOrDefault(c => c.StableId == this._selectedDestId)?.DisplayName ?? "-";

        UIHelpers.DrawButton(b, this._qtyMinusBtn, "-", this._qtyMinusBtn.Contains(mx, my));
        UIHelpers.DrawRoundedPanel(b, this._qtyBox, UITheme.SurfaceElevated, UITheme.Border, UITheme.RadiusControl, 1);
        string qtyStr = this._selectedQuantity.ToString("N0");
        Vector2 qSize = Game1.smallFont.MeasureString(qtyStr);
        b.DrawString(
            Game1.smallFont,
            qtyStr,
            new Vector2(this._qtyBox.X + (this._qtyBox.Width - qSize.X) / 2f, this._qtyBox.Y + (this._qtyBox.Height - qSize.Y) / 2f + 1f),
            UITheme.TextPrimary);
        UIHelpers.DrawButton(b, this._qtyPlusBtn, "+", this._qtyPlusBtn.Contains(mx, my));
        UIHelpers.DrawButton(b, this._qtyMaxBtn, "Max", this._qtyMaxBtn.Contains(mx, my));

        UIHelpers.DrawButton(b, this._takeBtn, $"Pegar ({this._selectedQuantity:N0})", this._takeBtn.Contains(mx, my), isPrimary: true);

        // FIX: ">" em vez de "→" porque Game1.smallFont não possui o glifo Unicode →
        UIHelpers.DrawButton(b, this._cycleDestBtn, $"Para: {destName}", this._cycleDestBtn.Contains(mx, my));
        UIHelpers.DrawButton(b, this._transferBtn, this._i18n.Get("ui.transfer"), this._transferBtn.Contains(mx, my), isPrimary: true);
        UIHelpers.DrawButton(b, this._moveAllBtn, this._i18n.Get("ui.move_all"), this._moveAllBtn.Contains(mx, my));
        UIHelpers.DrawButton(b, this._organizeBtn, this._i18n.Get("ui.auto_organize"), this._organizeBtn.Contains(mx, my));
    }

    private static void DrawFittedText(
        SpriteBatch b,
        string text,
        Vector2 position,
        float maxWidth,
        Color color,
        float baseScale)
    {
        if (string.IsNullOrEmpty(text) || maxWidth <= 0)
            return;

        Vector2 raw = Game1.smallFont.MeasureString(text);
        float scale = raw.X * baseScale > maxWidth
            ? Math.Max(0.72f, maxWidth / raw.X)
            : baseScale;
        string display = raw.X * scale > maxWidth
            ? UIHelpers.Truncate(Game1.smallFont, text, maxWidth / scale)
            : text;

        b.DrawString(Game1.smallFont, display, position, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0.9f);
    }


    private void EnsureValidSelection(StoredItem item, IReadOnlyList<StorageContainer> allContainers)
    {
        if (this._selectedSourceId is null || item.Locations.All(l => l.ContainerId != this._selectedSourceId))
            this._selectedSourceId = item.Locations.FirstOrDefault()?.ContainerId;

        if (this._selectedDestId is null || this._selectedDestId == this._selectedSourceId || allContainers.All(c => c.StableId != this._selectedDestId))
            this._selectedDestId = allContainers.FirstOrDefault(c => c.StableId != this._selectedSourceId)?.StableId;

        if (this._lastItemKey != item.GroupKey)
        {
            this._lastItemKey = item.GroupKey;
            this._selectedQuantity = 1;
        }

        int maxQty = item.Locations.FirstOrDefault(l => l.ContainerId == this._selectedSourceId)?.Quantity ?? 1;
        this._selectedQuantity = Math.Clamp(this._selectedQuantity, 1, Math.Max(1, maxQty));
    }
}