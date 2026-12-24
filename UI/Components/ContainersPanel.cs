using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using FarmKeep.Models;
using FarmKeep.Services;
using FarmKeep.UI.Rendering;

namespace FarmKeep.UI.Components;

public enum ContainerCardAction
{
  ViewContents,
  Rename,
  ToggleFavorite,
  Organize,
  Open,
  Favorite
}

/// <summary>Grade de cards de recipientes no estilo do FarmVault (3 colunas, ações rápidas no topo e barra limpa).</summary>
public sealed class ContainersPanel
{
  private static readonly Rectangle StarSourceRect = new(346, 400, 8, 8);

  private readonly LocalizationService _i18n;
  private readonly string _modDirectory;
  private readonly List<CardLayout> _cards = new();

  private int _page;
  private int _totalPages = 1;
  private Rectangle _prevBtn;
  private Rectangle _nextBtn;

  public Rectangle Bounds { get; private set; }

  public ContainersPanel(LocalizationService i18n, string modDirectory)
  {
    this._i18n = i18n;
    this._modDirectory = modDirectory;
  }

  public void ResetPage() => this._page = 0;

  public void UpdateLayout(Rectangle bounds, IReadOnlyList<StorageContainer> containers)
  {
    this.Bounds = bounds;
    this._cards.Clear();

    const int pad = 16;
    const int gap = 14;
    const int headerH = 44;
    const int footerH = 48;
    const int cardH = 168;

    int innerW = Math.Max(260, bounds.Width - pad * 2);
    int cols = innerW >= 880 ? 3 : innerW >= 580 ? 2 : 1;
    int cardW = (innerW - (cols - 1) * gap) / cols;

    int contentTop = bounds.Y + headerH + 12;
    int usableH = Math.Max(cardH, bounds.Bottom - footerH - pad - contentTop);
    int rows = Math.Max(1, (usableH + gap) / (cardH + gap));
    int perPage = Math.Max(1, cols * rows);

    this._totalPages = Math.Max(1, (int)Math.Ceiling(containers.Count / (double)perPage));
    this._page = Math.Clamp(this._page, 0, this._totalPages - 1);

    var pageItems = containers.Skip(this._page * perPage).Take(perPage).ToList();
    for (int i = 0; i < pageItems.Count; i++)
    {
      int col = i % cols;
      int row = i / cols;
      int x = bounds.X + pad + col * (cardW + gap);
      int y = contentTop + row * (cardH + gap);
      var cardRect = new Rectangle(x, y, cardW, cardH);

      // Mini botões no canto superior direito (Editar + Estrela)
      const int iconBtnW = 32;
      const int iconBtnH = 30;
      var favBtn = new Rectangle(cardRect.Right - 14 - iconBtnW, cardRect.Y + 14, iconBtnW, iconBtnH);
      var renBtn = new Rectangle(favBtn.X - 6 - iconBtnW, cardRect.Y + 14, iconBtnW, iconBtnH);

      // 2 botões largos na base (Ver Conteúdo + Organizar)
      int btnY = cardRect.Bottom - 44;
      const int btnH = 32;
      const int actionGap = 8;
      int innerCardW = cardRect.Width - 28;
      int viewW = (int)(innerCardW * 0.58f);
      int orgW = Math.Max(80, innerCardW - viewW - actionGap);

      var viewBtn = new Rectangle(cardRect.X + 14, btnY, viewW, btnH);
      var orgBtn = new Rectangle(viewBtn.Right + actionGap, btnY, orgW, btnH);

      this._cards.Add(new CardLayout(pageItems[i], cardRect, viewBtn, orgBtn, renBtn, favBtn));
    }

    int footerBtnY = bounds.Bottom - footerH + 7;
    int prevW = Math.Max(96, (int)Game1.smallFont.MeasureString(this._i18n.Get("ui.prev_page")).X + 26);
    int nextW = Math.Max(96, (int)Game1.smallFont.MeasureString(this._i18n.Get("ui.next_page")).X + 26);
    this._prevBtn = new Rectangle(bounds.X + 14, footerBtnY, prevW, 34);
    this._nextBtn = new Rectangle(bounds.Right - nextW - 14, footerBtnY, nextW, 34);
  }

  public (StorageContainer Container, ContainerCardAction Action)? HandleClick(int x, int y, IReadOnlyList<StorageContainer> containers)
  {
    if (this._prevBtn.Contains(x, y) && this._page > 0)
    {
      this._page--;
      this.UpdateLayout(this.Bounds, containers);
      return null;
    }

    if (this._nextBtn.Contains(x, y) && this._page < this._totalPages - 1)
    {
      this._page++;
      this.UpdateLayout(this.Bounds, containers);
      return null;
    }

    foreach (var card in this._cards)
    {
      if (card.ViewBtn.Contains(x, y))
        return (card.Container, ContainerCardAction.ViewContents);
      if (card.OrganizeBtn.Contains(x, y))
        return (card.Container, ContainerCardAction.Organize);
      if (card.RenameBtn.Contains(x, y))
        return (card.Container, ContainerCardAction.Rename);
      if (card.FavoriteBtn.Contains(x, y))
        return (card.Container, ContainerCardAction.ToggleFavorite);
    }

    return null;
  }

  public void Draw(SpriteBatch b, IReadOnlyList<StorageContainer> containers, string? headerTitle = null)
  {
    UIHelpers.DrawRoundedPanel(b, this.Bounds, UITheme.Surface, UITheme.Border, UITheme.RadiusPanel, 1);

    // Barra superior limpa com título e contagem
    string titleHeader = headerTitle ?? this._i18n.Get("ui.containers");
    string countHeader = this._i18n.Get("ui.containers_count", new { count = containers.Count });
    b.DrawString(Game1.smallFont, titleHeader, new Vector2(this.Bounds.X + 16, this.Bounds.Y + 11), UITheme.Accent);
    Vector2 cSize = Game1.smallFont.MeasureString(countHeader) * 0.85f;
    b.DrawString(Game1.smallFont, countHeader, new Vector2(this.Bounds.Right - 16 - cSize.X, this.Bounds.Y + 14), UITheme.TextSecondary, 0f, Vector2.Zero, 0.85f, SpriteEffects.None, 0.9f);
    b.Draw(Game1.staminaRect, new Rectangle(this.Bounds.X + 12, this.Bounds.Y + 44, this.Bounds.Width - 24, 1), UITheme.BorderSubtle);

    if (containers.Count == 0)
    {
      string empty = this._i18n.Get("ui.no_containers_found");
      Vector2 size = Game1.smallFont.MeasureString(empty);
      b.DrawString(Game1.smallFont, empty, new Vector2(this.Bounds.Center.X - size.X / 2f, this.Bounds.Y + 110), UITheme.TextMuted);
      return;
    }

    int mx = Game1.getMouseX();
    int my = Game1.getMouseY();

    foreach (var card in this._cards)
    {
      var c = card.Container;
      bool fav = c.Metadata.IsFavorite;
      bool cardHover = card.Bounds.Contains(mx, my);
      float pct = c.Capacity > 0 ? Math.Clamp(c.OccupiedSlots / (float)c.Capacity, 0f, 1f) : 0f;
      Color fillCol = c.IsFull ? UITheme.Danger : pct >= 0.85f ? UITheme.Warning : UITheme.Accent;

      UIHelpers.DrawRoundedPanel(
          b,
          card.Bounds,
          UITheme.SurfaceElevated,
          fav ? UITheme.Accent : cardHover ? UITheme.Border : UITheme.BorderSubtle,
          UITheme.RadiusControl,
          1);

      // Ícone do recipiente
      string? imgFile = c.Kind switch
      {
        StorageContainerKind.Refrigerator or StorageContainerKind.MiniFridge => "Mini-Fridge.png",
        StorageContainerKind.Special => c.LocationGroup == "Barn" ? "Brown_Cow.png" : c.LocationGroup == "Coop" ? "Brown_Chicken.png" : "ShippingBox.png",
        StorageContainerKind.PlayerInventory => null,
        _ => "Big_Chest.png"
      };
      Rectangle iconBox = new(card.Bounds.X + 14, card.Bounds.Y + 14, 46, 46);
      UIHelpers.DrawRoundedPanel(b, iconBox, UITheme.Surface, UITheme.Border, 10, 1);
      Texture2D? img = imgFile is not null ? UIHelpers.LoadModImage(this._modDirectory, imgFile) : null;
      if (img is not null)
        b.Draw(img, new Rectangle(iconBox.X + 6, iconBox.Y + 6, 34, 34), Color.White);

      // Título + ID em âmbar + Localização
      float tx = iconBox.Right + 10;
      float titleMaxW = Math.Max(40, card.RenameBtn.X - tx - 8);
      float locMaxW = Math.Max(40, card.Bounds.Right - 14 - tx);

      string title = UIHelpers.Truncate(Game1.smallFont, c.DisplayName, titleMaxW);
      b.DrawString(Game1.smallFont, title, new Vector2(tx, card.Bounds.Y + 12), UITheme.TextPrimary);

      string idFit = UIHelpers.Truncate(Game1.smallFont, c.StableId, titleMaxW / 0.78f);
      b.DrawString(Game1.smallFont, idFit, new Vector2(tx, card.Bounds.Y + 35), UITheme.Accent, 0f, Vector2.Zero, 0.78f, SpriteEffects.None, 0.9f);

      string locText = $"{c.LocationDisplayName} ({c.TileLocation.X}, {c.TileLocation.Y})";
      string locFit = UIHelpers.Truncate(Game1.smallFont, locText, locMaxW / 0.76f);
      b.DrawString(Game1.smallFont, locFit, new Vector2(tx, card.Bounds.Y + 55), UITheme.TextSecondary, 0f, Vector2.Zero, 0.76f, SpriteEffects.None, 0.9f);

      // Botão editar (lápis desenhado) + botão estrela nativa
      UIHelpers.DrawButton(b, card.RenameBtn, string.Empty, card.RenameBtn.Contains(mx, my));
      Color penColor = card.RenameBtn.Contains(mx, my) ? UITheme.TextPrimary : UITheme.TextSecondary;
      float angle = MathHelper.ToRadians(-45f);
      Vector2 penCenter = new(card.RenameBtn.Center.X, card.RenameBtn.Center.Y);
      b.Draw(Game1.staminaRect, penCenter, null, penColor, angle, new Vector2(0.5f, 0.5f), new Vector2(12f, 3.5f), SpriteEffects.None, 0.9f);
      b.Draw(Game1.staminaRect, penCenter + new Vector2(-5.5f, 5.5f), null, penColor, angle, new Vector2(0.5f, 0.5f), new Vector2(3f, 2f), SpriteEffects.None, 0.9f);

      UIHelpers.DrawButton(b, card.FavoriteBtn, string.Empty, card.FavoriteBtn.Contains(mx, my), isActive: fav);
      b.Draw(
          Game1.mouseCursors,
          new Rectangle(card.FavoriteBtn.Center.X - 9, card.FavoriteBtn.Center.Y - 9, 18, 18),
          StarSourceRect,
          fav ? Color.White : new Color(135, 120, 100));

      // Slots ocupados + porcentagem (bem acima da barra)
      string capLabel = $"{this._i18n.Get("ui.slots")}: {c.OccupiedSlots}/{c.Capacity}";
      string pctText = $"{(int)Math.Round(pct * 100)}%";
      Vector2 pctSize = Game1.smallFont.MeasureString(pctText) * 0.78f;

      b.DrawString(Game1.smallFont, capLabel, new Vector2(card.Bounds.X + 14, card.Bounds.Y + 82), UITheme.TextMuted, 0f, Vector2.Zero, 0.78f, SpriteEffects.None, 0.9f);
      b.DrawString(Game1.smallFont, pctText, new Vector2(card.Bounds.Right - 14 - pctSize.X, card.Bounds.Y + 82), fillCol, 0f, Vector2.Zero, 0.78f, SpriteEffects.None, 0.9f);

      // Barra de progresso arredondada
      var barBg = new Rectangle(card.Bounds.X + 14, card.Bounds.Y + 106, card.Bounds.Width - 28, 8);
      UIHelpers.DrawRoundedPanel(b, barBg, UITheme.Surface, UITheme.BorderSubtle, 4, 1);

      int fillW = (int)(barBg.Width * pct);
      if (fillW > 0)
      {
        var barFill = new Rectangle(barBg.X, barBg.Y, Math.Max(4, fillW), barBg.Height);
        if (barFill.Width >= 8)
          UIHelpers.DrawRoundedPanel(b, barFill, fillCol, Color.Transparent, 4, 0);
        else
          b.Draw(Game1.staminaRect, barFill, fillCol);
      }

      // 2 botões largos na base
      UIHelpers.DrawButton(b, card.ViewBtn, this._i18n.Get("ui.view_contents"), card.ViewBtn.Contains(mx, my));
      UIHelpers.DrawButton(b, card.OrganizeBtn, this._i18n.Get("ui.auto_organize"), card.OrganizeBtn.Contains(mx, my), isActive: true);
    }

    // Rodapé de paginação
    b.Draw(Game1.staminaRect, new Rectangle(this.Bounds.X + 10, this.Bounds.Bottom - 48, this.Bounds.Width - 20, 1), UITheme.BorderSubtle);
    UIHelpers.DrawButton(b, this._prevBtn, this._i18n.Get("ui.prev_page"), this._prevBtn.Contains(mx, my));
    UIHelpers.DrawButton(b, this._nextBtn, this._i18n.Get("ui.next_page"), this._nextBtn.Contains(mx, my));

    string pageLabel = $"{countHeader}  ·  {this._i18n.Get("ui.page_indicator", new { current = this._page + 1, total = this._totalPages })}";
    float midSpace = this._nextBtn.X - this._prevBtn.Right - 16;
    string fitFooter = UIHelpers.Truncate(Game1.smallFont, pageLabel, midSpace);
    Vector2 fSize = Game1.smallFont.MeasureString(fitFooter);
    b.DrawString(Game1.smallFont, fitFooter, new Vector2(this._prevBtn.Right + 8 + (midSpace - fSize.X) / 2f, this._prevBtn.Y + 7), UITheme.TextSecondary);
  }

  private sealed record CardLayout(
      StorageContainer Container,
      Rectangle Bounds,
      Rectangle ViewBtn,
      Rectangle OrganizeBtn,
      Rectangle RenameBtn,
      Rectangle FavoriteBtn);
}