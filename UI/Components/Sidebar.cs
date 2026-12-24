using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using FarmKeep.Models;
using FarmKeep.Services;
using FarmKeep.UI.Rendering;

namespace FarmKeep.UI.Components;

/// <summary>Sidebar arredondada com ícones centralizados, auto-fit de texto e card resumo.</summary>
public sealed class Sidebar
{
    private static readonly (SidebarScope Scope, string LabelKey, string FallbackIconId, string? ImageFile)[] NavigationItems =
    {
        (SidebarScope.AllItems, "nav.all_items", "(O)74", null),
        (SidebarScope.Chests, "nav.chests", "(BC)130", "Big_Chest.png"),
        (SidebarScope.Refrigerators, "nav.refrigerators", "(BC)216", "Mini-Fridge.png"),
        (SidebarScope.OtherContainers, "nav.other_containers", "(BC)165", "ShippingBox.png"),
        (SidebarScope.Farmhouse, "nav.farmhouse", "(O)78", null),
        (SidebarScope.Barn, "nav.barn", "(O)184", "Deluxe_Barn.png"),
        (SidebarScope.Coop, "nav.coop", "(O)176", "Coop.png"),
        (SidebarScope.Shed, "nav.shed", "(O)388", "Big_Shed.png"),
        (SidebarScope.Farm, "nav.farm", "(O)24", "Mystic_Tree_Portrait.png"),
        (SidebarScope.OtherLocations, "nav.other_locations", "(O)16", null),
        (SidebarScope.Favorites, "nav.favorites", "(O)434", null)
    };

    private readonly LocalizationService _i18n;
    private readonly string _modDirectory;
    private readonly Dictionary<SidebarScope, Item> _fallbackIcons;
    private readonly List<(SidebarScope Scope, string LabelKey, string? ImageFile, Rectangle Bounds)> _entries = new();

    public Sidebar(LocalizationService i18n, string modDirectory)
    {
        this._i18n = i18n;
        this._modDirectory = modDirectory;
        this._fallbackIcons = NavigationItems.ToDictionary(
            entry => entry.Scope,
            entry => ItemRegistry.Create(entry.FallbackIconId));
    }

    public Rectangle Bounds { get; private set; }

    public void UpdateLayout(Rectangle bounds)
    {
        this.Bounds = bounds;
        this._entries.Clear();

        int rowY = bounds.Y + 12;
        int rowHeight = 36;
        int rowGap = 4;
        int footerReserve = 86;

        for (int i = 0; i < NavigationItems.Length; i++)
        {
            if (i == 4 || i == 10)
                rowY += 10;

            if (rowY + rowHeight > bounds.Bottom - footerReserve)
                break;

            var entry = NavigationItems[i];
            Rectangle row = new(bounds.X + 10, rowY, bounds.Width - 20, rowHeight);
            this._entries.Add((entry.Scope, entry.LabelKey, entry.ImageFile, row));
            rowY += rowHeight + rowGap;
        }
    }

    public SidebarScope? HandleClick(int x, int y)
    {
        foreach (var entry in this._entries)
        {
            if (entry.Bounds.Contains(x, y))
                return entry.Scope;
        }
        return null;
    }

    public void Draw(SpriteBatch b, SidebarScope activeScope, Func<SidebarScope, int> countProvider, int totalQuantity)
    {
        UIHelpers.DrawRoundedPanel(b, this.Bounds, UITheme.Surface, UITheme.Border, UITheme.RadiusPanel, 1);

        int mouseX = Game1.getMouseX();
        int mouseY = Game1.getMouseY();

        foreach (var entry in this._entries)
        {
            bool active = entry.Scope == activeScope;
            bool hovered = entry.Bounds.Contains(mouseX, mouseY);

            if (active)
                UIHelpers.DrawRoundedPanel(b, entry.Bounds, UITheme.Accent, UITheme.AccentHover, UITheme.RadiusControl, 1);
            else if (hovered)
                UIHelpers.DrawRoundedPanel(b, entry.Bounds, UITheme.SurfaceHover, Color.Transparent, UITheme.RadiusControl, 0);

            // Caixa fixa de 24x24 perfeitamente centralizada na linha
            Rectangle iconRect = new(entry.Bounds.X + 9, entry.Bounds.Y + (entry.Bounds.Height - 24) / 2, 24, 24);
            Texture2D? img = entry.ImageFile is not null ? UIHelpers.LoadModImage(this._modDirectory, entry.ImageFile) : null;
            if (img is not null)
            {
                b.Draw(img, iconRect, Color.White);
            }
            else
            {
                // FIX: No Stardew 1.6, Object.drawInMenu ancora o centro do sprite em (location + 32, location + 32).
                Item fallback = this._fallbackIcons[entry.Scope];
                Vector2 centeredLocation = new(iconRect.Center.X - 32f, iconRect.Center.Y - 32f);
                fallback.drawInMenu(b, centeredLocation, 0.38f, 1f, 0.86f, StackDrawType.Hide, Color.White, false);
            }

            // Mede o contador primeiro para garantir folga real
            string count = countProvider(entry.Scope).ToString();
            Vector2 countSize = Game1.smallFont.MeasureString(count);
            float labelX = entry.Bounds.X + 40;
            float countX = entry.Bounds.Right - countSize.X - 10;
            float maxLabelWidth = Math.Max(48, countX - 10 - labelX);

            string rawLabel = this._i18n.Get(entry.LabelKey);
            Vector2 labelSize = Game1.smallFont.MeasureString(rawLabel);
            float labelScale = labelSize.X > maxLabelWidth ? Math.Max(0.76f, maxLabelWidth / labelSize.X) : 1f;
            string finalLabel = labelSize.X * labelScale > maxLabelWidth
                ? UIHelpers.Truncate(Game1.smallFont, rawLabel, maxLabelWidth / labelScale)
                : rawLabel;

            Color fg = active ? UITheme.AccentDarkText : UITheme.TextPrimary;
            Color countFg = active ? UITheme.AccentDarkText : UITheme.TextMuted;

            float labelY = entry.Bounds.Y + (entry.Bounds.Height - labelSize.Y * labelScale) / 2f + 1f;
            float countY = entry.Bounds.Y + (entry.Bounds.Height - countSize.Y) / 2f + 1f;

            b.DrawString(Game1.smallFont, finalLabel, new Vector2(labelX, labelY), fg, 0f, Vector2.Zero, labelScale, SpriteEffects.None, 0.9f);
            b.DrawString(Game1.smallFont, count, new Vector2(countX, countY), countFg);
        }

        // Card resumo no rodapé sem truncar "Quantidade Total"
        Rectangle summary = new(this.Bounds.X + 10, this.Bounds.Bottom - 74, this.Bounds.Width - 20, 64);
        UIHelpers.DrawRoundedPanel(b, summary, UITheme.SurfaceElevated, UITheme.Border, UITheme.RadiusControl, 1);

        Texture2D? coop = UIHelpers.LoadModImage(this._modDirectory, "Coop.png");
        if (coop is not null)
            b.Draw(coop, new Rectangle(summary.X + 8, summary.Y + 12, 40, 40), Color.White);

        int textStartX = summary.X + (coop is not null ? 54 : 12);
        float maxSummaryW = Math.Max(40, summary.Right - textStartX - 8);
        string qtyTitle = this._i18n.Get("ui.total_quantity");
        Vector2 titleSize = Game1.smallFont.MeasureString(qtyTitle);
        float titleScale = titleSize.X > maxSummaryW ? Math.Max(0.72f, maxSummaryW / titleSize.X) : 0.88f;

        b.DrawString(
            Game1.smallFont,
            qtyTitle,
            new Vector2(textStartX, summary.Y + 11),
            UITheme.TextSecondary,
            0f,
            Vector2.Zero,
            titleScale,
            SpriteEffects.None,
            0.9f);

        UIHelpers.DrawShadowedString(
            b,
            Game1.smallFont,
            totalQuantity.ToString("N0"),
            new Vector2(textStartX, summary.Y + 31),
            UITheme.TextPrimary);
    }
}