using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using FarmKeep.Config;
using FarmKeep.Services;
using FarmKeep.UI.Rendering;

namespace FarmKeep.UI.Components;

/// <summary>Painel arredondado de configurações agrupado por seção e ligado ao ModConfig real.</summary>
public sealed class SettingsPanel
{
  private readonly LocalizationService _i18n;
  private readonly List<ToggleLayout> _toggles = new();
  private readonly List<SectionHeader> _headers = new();

  public Rectangle Bounds { get; private set; }

  public SettingsPanel(LocalizationService i18n)
  {
    this._i18n = i18n;
  }

  private string T(string key, string fallback)
  {
    string value = this._i18n.Get(key);
    return string.IsNullOrWhiteSpace(value)
        || value == key
        || value.StartsWith("(no translation", StringComparison.OrdinalIgnoreCase)
        ? fallback
        : value;
  }

  public void UpdateLayout(Rectangle bounds, ModConfig config)
  {
    this.Bounds = bounds;
    this._toggles.Clear();
    this._headers.Clear();

    var sections = new (string Title, (string LabelKey, Func<ModConfig, bool> Get, Action<ModConfig, bool> Set)[] Items)[]
    {
            (
                this.T("ui.settings_scan", "Escaneamento"),
                new (string, Func<ModConfig, bool>, Action<ModConfig, bool>)[]
                {
                    ("config.scan_farm_locations", c => c.ScanFarmLocations, (c, v) => c.ScanFarmLocations = v),
                    ("config.scan_farm_buildings", c => c.ScanFarmBuildings, (c, v) => c.ScanFarmBuildings = v),
                    ("config.scan_farmhouse", c => c.ScanFarmhouse, (c, v) => c.ScanFarmhouse = v),
                    ("config.scan_other_locations", c => c.ScanOtherLocations, (c, v) => c.ScanOtherLocations = v),
                    ("config.include_refrigerators", c => c.IncludeRefrigerators, (c, v) => c.IncludeRefrigerators = v),
                    ("config.include_special_containers", c => c.IncludeSpecialContainers, (c, v) => c.IncludeSpecialContainers = v),
                    ("config.include_player_inventory", c => c.IncludePlayerInventory, (c, v) => c.IncludePlayerInventory = v),
                }
            ),
            (
                this.T("ui.settings_display", "Interface e Exibição"),
                new (string, Func<ModConfig, bool>, Action<ModConfig, bool>)[]
                {
                    ("config.show_item_icons", c => c.ShowItemIcons, (c, v) => c.ShowItemIcons = v),
                    ("config.show_total_quantity", c => c.ShowTotalQuantity, (c, v) => c.ShowTotalQuantity = v),
                    ("config.show_container_locations", c => c.ShowContainerLocations, (c, v) => c.ShowContainerLocations = v),
                    ("config.show_item_details", c => c.ShowItemDetails, (c, v) => c.ShowItemDetails = v),
                }
            ),
            (
                this.T("ui.settings_behavior", "Comportamento e Alertas"),
                new (string, Func<ModConfig, bool>, Action<ModConfig, bool>)[]
                {
                    ("config.show_notifications", c => c.ShowNotifications, (c, v) => c.ShowNotifications = v),
                    ("config.confirm_bulk_transfers", c => c.ConfirmBulkTransfers, (c, v) => c.ConfirmBulkTransfers = v),
                }
            )
    };

    bool compact = bounds.Height < 580;
    const int pad = 20;
    const int gap = 10;
    int rowH = compact ? 38 : 44;
    int sectionGap = compact ? 10 : 16;
    int cols = bounds.Width >= 620 ? 2 : 1;
    int rowW = (bounds.Width - pad * 2 - (cols - 1) * gap) / cols;

    int cursorY = bounds.Y + (compact ? 54 : 64);

    foreach (var section in sections)
    {
      if (cursorY + 26 > bounds.Bottom - pad)
        break;

      this._headers.Add(new SectionHeader(section.Title, bounds.X + pad, cursorY, bounds.Width - pad * 2));
      cursorY += compact ? 26 : 30;

      for (int i = 0; i < section.Items.Length; i++)
      {
        int col = i % cols;
        int row = i / cols;
        int x = bounds.X + pad + col * (rowW + gap);
        int y = cursorY + row * (rowH + gap);

        if (y + rowH > bounds.Bottom - pad)
          continue;

        var item = section.Items[i];
        this._toggles.Add(new ToggleLayout(item.LabelKey, item.Get, item.Set, new Rectangle(x, y, rowW, rowH)));
      }

      int totalRows = (int)Math.Ceiling(section.Items.Length / (double)cols);
      cursorY += totalRows * rowH + Math.Max(0, totalRows - 1) * gap + sectionGap;
    }
  }

  public bool HandleClick(int x, int y, ModConfig config)
  {
    foreach (var toggle in this._toggles)
    {
      if (!toggle.Bounds.Contains(x, y))
        continue;

      bool current = toggle.Get(config);
      toggle.Set(config, !current);
      return true;
    }
    return false;
  }

  public void Draw(SpriteBatch b, ModConfig config)
  {
    UIHelpers.DrawRoundedPanel(b, this.Bounds, UITheme.Surface, UITheme.Border, UITheme.RadiusPanel, 1);

    // Cabeçalho
    b.DrawString(Game1.smallFont, this.T("ui.settings", "Configurações"), new Vector2(this.Bounds.X + 20, this.Bounds.Y + 14), UITheme.Accent);
    string hint = this.T("ui.settings_hint", "Clique em uma opção para ativar ou desativar");
    b.DrawString(Game1.smallFont, hint, new Vector2(this.Bounds.X + 20, this.Bounds.Y + 36), UITheme.TextMuted, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 0.9f);

    // Cabeçalhos de seção
    foreach (var header in this._headers)
    {
      b.DrawString(Game1.smallFont, header.Title, new Vector2(header.X, header.Y), UITheme.TextSecondary, 0f, Vector2.Zero, 0.88f, SpriteEffects.None, 0.9f);
      b.Draw(Game1.staminaRect, new Rectangle(header.X, header.Y + 23, header.Width, 1), UITheme.BorderSubtle);
    }

    int mx = Game1.getMouseX();
    int my = Game1.getMouseY();

    foreach (var toggle in this._toggles)
    {
      bool active = toggle.Get(config);
      bool hovered = toggle.Bounds.Contains(mx, my);

      UIHelpers.DrawRoundedPanel(
          b,
          toggle.Bounds,
          hovered ? UITheme.SurfaceHover : UITheme.SurfaceElevated,
          active ? UITheme.Accent : UITheme.BorderSubtle,
          UITheme.RadiusControl,
          1);

      string label = UIHelpers.Truncate(Game1.smallFont, this._i18n.Get(toggle.LabelKey), toggle.Bounds.Width - 78);
      Vector2 lSize = Game1.smallFont.MeasureString(label);
      b.DrawString(
          Game1.smallFont,
          label,
          new Vector2(toggle.Bounds.X + 14, toggle.Bounds.Y + (toggle.Bounds.Height - lSize.Y) / 2f + 1f),
          active ? UITheme.TextPrimary : UITheme.TextSecondary);

      var pill = new Rectangle(toggle.Bounds.Right - 58, toggle.Bounds.Y + (toggle.Bounds.Height - 24) / 2, 46, 24);
      UIHelpers.DrawRoundedPanel(b, pill, active ? UITheme.AccentSoft : UITheme.Surface, active ? UITheme.Accent : UITheme.Border, 12, 1);

      var knob = new Rectangle(active ? pill.Right - 20 : pill.X + 4, pill.Y + 4, 16, 16);
      UIHelpers.DrawRoundedPanel(b, knob, active ? UITheme.Accent : UITheme.TextMuted, Color.Transparent, 8, 0);
    }
  }

  private sealed record SectionHeader(string Title, int X, int Y, int Width);

  private sealed record ToggleLayout(
      string LabelKey,
      Func<ModConfig, bool> Get,
      Action<ModConfig, bool> Set,
      Rectangle Bounds);
}