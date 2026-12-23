using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using FarmKeep.Models;
using FarmKeep.Services;
using FarmKeep.UI.Rendering;

namespace FarmKeep.UI.Components;

/// <summary>Permanent vertical sidebar navigation listing storage categories, locations, and favorites.</summary>
public sealed class Sidebar
{
    private static readonly (SidebarScope Scope, string LabelKey, string IconId)[] NavigationItems =
    {
        (SidebarScope.AllStorage, "nav.all_storage", "(BC)130"),
        (SidebarScope.AllItems, "nav.all_items", "(O)74"),
        (SidebarScope.Chests, "nav.chests", "(BC)130"),
        (SidebarScope.Refrigerators, "nav.refrigerators", "(BC)216"),
        (SidebarScope.OtherContainers, "nav.other_containers", "(BC)165"),
        (SidebarScope.Farmhouse, "nav.farmhouse", "(O)78"),
        (SidebarScope.Barn, "nav.barn", "(O)184"),
        (SidebarScope.Coop, "nav.coop", "(O)176"),
        (SidebarScope.Shed, "nav.shed", "(O)388"),
        (SidebarScope.Farm, "nav.farm", "(O)24"),
        (SidebarScope.OtherLocations, "nav.other_locations", "(O)16"),
        (SidebarScope.Favorites, "nav.favorites", "(O)434")
    };

    private readonly LocalizationService _i18n;
    private readonly Dictionary<SidebarScope, Item> _icons = NavigationItems.ToDictionary(
        entry => entry.Scope,
        entry => ItemRegistry.Create(entry.IconId));
    private readonly List<(SidebarScope Scope, string LabelKey, Item Icon, Rectangle Bounds)> _entries = new();

    public Sidebar(LocalizationService i18n)
    {
        this._i18n = i18n;
    }

    public Rectangle Bounds { get; private set; }

    public void UpdateLayout(Rectangle bounds)
    {
        this.Bounds = bounds;
        this._entries.Clear();

        int rowY = bounds.Y + 12;
        int rowHeight = 32;
        int rowGap = 4;

        foreach ((SidebarScope scope, string key, _) in NavigationItems)
        {
            if (rowY + rowHeight > bounds.Bottom - 8)
                break;

            Rectangle row = new(bounds.X + 8, rowY, bounds.Width - 16, rowHeight);
            this._entries.Add((scope, key, this._icons[scope], row));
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

    public void Draw(SpriteBatch b, SidebarScope activeScope, Func<SidebarScope, int> countProvider)
    {
        UIHelpers.DrawPanel(b, this.Bounds, UITheme.Surface, UITheme.BorderSubtle, 1);

        int mouseX = Game1.getMouseX();
        int mouseY = Game1.getMouseY();

        foreach (var entry in this._entries)
        {
            bool active = entry.Scope == activeScope;
            bool hovered = entry.Bounds.Contains(mouseX, mouseY);

            if (active)
                UIHelpers.DrawPanel(b, entry.Bounds, UITheme.AccentSoft, UITheme.Accent, 1);
            else if (hovered)
                b.Draw(Game1.staminaRect, entry.Bounds, UITheme.SurfaceHover);

            bool isBigCraftable = entry.Icon is StardewValley.Object obj && obj.bigCraftable.Value;
            float iconScale = isBigCraftable ? 0.2f : 0.35f;
            float iconWidth = 64 * iconScale;
            float iconHeight = iconWidth * (isBigCraftable ? 2 : 1);
            Vector2 iconPosition = new(
                entry.Bounds.X + 4 + (28 - iconWidth) / 2f,
                entry.Bounds.Y + (entry.Bounds.Height - iconHeight) / 2f);
            entry.Icon.drawInMenu(b, iconPosition, iconScale, 1f, 0.86f, StackDrawType.Hide, Color.White, false);

            string label = UIHelpers.Truncate(Game1.smallFont, this._i18n.Get(entry.LabelKey), entry.Bounds.Width - 54);
            Color fg = active ? UITheme.Accent : UITheme.TextPrimary;
            b.DrawString(Game1.smallFont, label, new Vector2(entry.Bounds.X + 38, entry.Bounds.Y + 7), fg);

            string count = countProvider(entry.Scope).ToString();
            Vector2 countSize = Game1.smallFont.MeasureString(count);
            b.DrawString(
                Game1.smallFont,
                count,
                new Vector2(entry.Bounds.Right - countSize.X - 10, entry.Bounds.Y + 7),
                active ? UITheme.Accent : UITheme.TextMuted);
        }
    }
}
