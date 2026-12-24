using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;
using FarmKeep.Core;
using FarmKeep.Models;
using FarmKeep.Services;
using FarmKeep.UI.Components;
using FarmKeep.UI.Rendering;

namespace FarmKeep.UI;

/// <summary>Menu principal arredondado do FarmKeep sem textos truncados ou sobrepostos.</summary>
public sealed class StorageMenu : IClickableMenu
{
    private readonly StorageManager _manager;
    private readonly LocalizationService _i18n;
    private readonly string _modDirectory;
    private readonly Sidebar _sidebar;
    private readonly SearchBar _searchBar;
    private readonly ItemGrid _itemGrid;
    private readonly ItemDetailsPanel _detailsPanel;

    private SidebarScope _activeScope = SidebarScope.AllItems;
    private StorageCategory _activeCategory = StorageCategory.All;
    private InventorySortMode _sortMode = InventorySortMode.QuantityDesc;
    private string _searchQuery = string.Empty;
    private int _currentPage;
    private StoredItem? _selectedItem;
    private IReadOnlyList<StoredItem> _filteredItems = Array.Empty<StoredItem>();

    private Rectangle _gridPanelBounds;
    private Rectangle _closeButton;
    private Rectangle _refreshButton;
    private Rectangle _categoryButton;
    private Rectangle _sortButton;
    private Rectangle _prevPageButton;
    private Rectangle _nextPageButton;



    public StorageMenu(StorageManager manager, LocalizationService i18n, string modDirectory)
        : base(0, 0, Math.Min(1340, Game1.uiViewport.Width - 48), Math.Min(780, Game1.uiViewport.Height - 48), showUpperRightCloseButton: false)
    {
        this._manager = manager;
        this._i18n = i18n;
        this._modDirectory = modDirectory;
        this._sidebar = new Sidebar(i18n, modDirectory);
        this._searchBar = new SearchBar(i18n.Get("ui.search_placeholder"));
        this._itemGrid = new ItemGrid(i18n);
        this._detailsPanel = new ItemDetailsPanel(i18n, modDirectory);

        this.RecalculateLayout();
        this.RefreshView();
        this._manager.StateChanged += this.OnStateChanged;
    }

    protected override void cleanupBeforeExit()
    {
        this._manager.StateChanged -= this.OnStateChanged;
        base.cleanupBeforeExit();
    }

    private void OnStateChanged() => this.RefreshView();

    private void RecalculateLayout()
    {
        this.width = Math.Clamp(Game1.uiViewport.Width - 48, 860, 1380);
        this.height = Math.Clamp(Game1.uiViewport.Height - 48, 560, 820);
        this.xPositionOnScreen = (Game1.uiViewport.Width - this.width) / 2;
        this.yPositionOnScreen = (Game1.uiViewport.Height - this.height) / 2;

        int pad = UITheme.OuterPadding;
        int gap = UITheme.PanelGap;
        int contentY = this.yPositionOnScreen + UITheme.HeaderHeight + pad;
        int contentH = this.height - UITheme.HeaderHeight - pad * 2;

        // Botões do topo medidos dinamicamente (nunca cortam "Atual..." ou "Fec...")
        int sidebarW = Math.Clamp(this.width / 4, 248, 286);
        this._sidebar.UpdateLayout(new Rectangle(this.xPositionOnScreen + pad, contentY, sidebarW, contentH));

        int detailsW = this._manager.Config.ShowItemDetails
            ? Math.Clamp(this.width / 4 + 24, 292, 340)
            : 0;
        int mainX = this._sidebar.Bounds.Right + gap;
        int mainW = this.width - sidebarW - detailsW - pad * 2 - gap * (detailsW > 0 ? 2 : 1);

        int toolbarH = 40;
        string catText = this._i18n.GetCategoryName(this._activeCategory);
        string sortText = this._i18n.GetSortName(this._sortMode);
        int categoryW = Math.Clamp((int)Game1.smallFont.MeasureString(catText).X + 28, 86, 158);
        int sortW = Math.Clamp((int)Game1.smallFont.MeasureString(sortText).X + 28, 138, 240);
        int searchW = Math.Max(130, mainW - categoryW - sortW - 16);

        this._searchBar.UpdateLayout(new Rectangle(mainX, contentY, searchW, toolbarH));
        this._categoryButton = new Rectangle(this._searchBar.Bounds.Right + 8, contentY, categoryW, toolbarH);
        this._sortButton = new Rectangle(this._categoryButton.Right + 8, contentY, sortW, toolbarH);

        int footerH = 48;
        int gridY = contentY + toolbarH + 12;
        int gridPanelH = contentH - toolbarH - 12;
        this._gridPanelBounds = new Rectangle(mainX, gridY, mainW, gridPanelH);
        this._itemGrid.UpdateLayout(new Rectangle(mainX, gridY, mainW, gridPanelH - footerH), this.GetPageItems());

        int prevW = Math.Max(96, (int)Game1.smallFont.MeasureString(this._i18n.Get("ui.prev_page")).X + 26);
        int nextW = Math.Max(96, (int)Game1.smallFont.MeasureString(this._i18n.Get("ui.next_page")).X + 26);
        int footerBtnY = this._gridPanelBounds.Bottom - footerH + 7;
        this._prevPageButton = new Rectangle(this._gridPanelBounds.X + 12, footerBtnY, prevW, 34);
        this._nextPageButton = new Rectangle(this._gridPanelBounds.Right - nextW - 12, footerBtnY, nextW, 34);

        if (detailsW > 0)
            this._detailsPanel.UpdateLayout(new Rectangle(mainX + mainW + gap, contentY, detailsW, contentH));
    }

    private void RefreshView()
    {
        this._filteredItems = this._manager.GetFilteredItems(this._activeScope, this._searchQuery, this._activeCategory, this._sortMode);
        int totalPages = this.GetTotalPages();
        this._currentPage = Math.Clamp(this._currentPage, 0, Math.Max(0, totalPages - 1));

        if (this._selectedItem is not null)
            this._selectedItem = this._filteredItems.FirstOrDefault(i => i.GroupKey == this._selectedItem.GroupKey);

        this._itemGrid.UpdateLayout(new Rectangle(this._gridPanelBounds.X, this._gridPanelBounds.Y, this._gridPanelBounds.Width, this._gridPanelBounds.Height - 48), this.GetPageItems());
    }

    private IReadOnlyList<StoredItem> GetPageItems()
    {
        int perPage = Math.Max(1, this._manager.Config.ItemsPerPage);
        return this._filteredItems.Skip(this._currentPage * perPage).Take(perPage).ToList();
    }

    private int GetTotalPages()
    {
        int perPage = Math.Max(1, this._manager.Config.ItemsPerPage);
        return Math.Max(1, (int)Math.Ceiling(this._filteredItems.Count / (double)perPage));
    }

    public override void update(GameTime time)
    {
        base.update(time);
        if (this._searchBar.ConsumeChanged(out string newSearch))
        {
            this._searchQuery = newSearch;
            this._currentPage = 0;
            this.RefreshView();
        }
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (this._closeButton.Contains(x, y))
        {
            this.exitThisMenu(playSound);
            return;
        }

        if (this._refreshButton.Contains(x, y))
        {
            this._manager.RefreshNow();
            Game1.playSound("shwip");
            return;
        }

        if (this._sortButton.Contains(x, y))
        {
            var values = Enum.GetValues<InventorySortMode>();
            this._sortMode = values[((int)this._sortMode + 1) % values.Length];
            this.RefreshView();
            Game1.playSound("smallSelect");
            return;
        }

        if (this._categoryButton.Contains(x, y))
        {
            var categories = Enum.GetValues<StorageCategory>();
            this._activeCategory = categories[((int)this._activeCategory + 1) % categories.Length];
            this._currentPage = 0;
            this.RefreshView();
            Game1.playSound("smallSelect");
            return;
        }

        this._searchBar.HandleClick(x, y);

        SidebarScope? clickedScope = this._sidebar.HandleClick(x, y);
        if (clickedScope.HasValue)
        {
            this._activeScope = clickedScope.Value;
            this._currentPage = 0;
            this.RefreshView();
            Game1.playSound("smallSelect");
            return;
        }

        StoredItem? clickedItem = this._itemGrid.HandleClick(x, y);
        if (clickedItem is not null)
        {
            this._selectedItem = clickedItem;
            Game1.playSound("dwop");
            return;
        }

        if (this._prevPageButton.Contains(x, y) && this._currentPage > 0)
        {
            this._currentPage--;
            this.RefreshView();
            return;
        }

        if (this._nextPageButton.Contains(x, y) && this._currentPage < this.GetTotalPages() - 1)
        {
            this._currentPage++;
            this.RefreshView();
            return;
        }

        if (this._manager.Config.ShowItemDetails)
        {
            var action = this._detailsPanel.HandleClick(x, y, this._selectedItem, this._manager.Containers);
            if (action.HasValue)
            {
                if (action.Value.Action == "organize")
                {
                    this._manager.OrganizeContainer(action.Value.SourceId);
                    Game1.playSound("coin");
                }
                else if (action.Value.Action == "take" && this._selectedItem is not null)
                {
                    this._manager.TakeToPlayer(action.Value.SourceId, this._selectedItem, action.Value.Quantity);
                    Game1.playSound("dwop");
                }
                else if (action.Value.Action == "transfer" && this._selectedItem is not null)
                {
                    this._manager.RequestTransfer(action.Value.SourceId, action.Value.DestId, this._selectedItem, action.Value.Quantity);
                    Game1.playSound("coin");
                }
            }
        }

    }

    public override void receiveKeyPress(Keys key)
    {
        if (key == Keys.Escape)
        {
            this.exitThisMenu();
            return;
        }
        base.receiveKeyPress(key);
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        base.gameWindowSizeChanged(oldBounds, newBounds);
        this.RecalculateLayout();
        this.RefreshView();
    }

    public override void draw(SpriteBatch b)
    {
        b.Draw(Game1.staminaRect, new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height), UITheme.Backdrop);

        // Moldura principal arredondada com borda dourada
        Rectangle frame = new(this.xPositionOnScreen, this.yPositionOnScreen, this.width, this.height);
        UIHelpers.DrawRoundedPanel(b, frame, UITheme.WindowBg, UITheme.WindowBorderOuter, UITheme.RadiusWindow, 2);

        // Cabeçalho com Big_Chest.png
        int headerLineY = this.yPositionOnScreen + UITheme.HeaderHeight;
        b.Draw(Game1.staminaRect, new Rectangle(this.xPositionOnScreen + 16, headerLineY, this.width - 32, 1), UITheme.BorderSubtle);

        Texture2D? logo = UIHelpers.LoadModImage(this._modDirectory, "Big_Chest.png");
        if (logo is not null)
        {
            Rectangle logoBox = new(this.xPositionOnScreen + 18, this.yPositionOnScreen + 12, 40, 40);
            UIHelpers.DrawRoundedPanel(b, logoBox, UITheme.SurfaceElevated, UITheme.WindowBorderOuter, 10, 1);
            b.Draw(logo, new Rectangle(logoBox.X + 5, logoBox.Y + 5, 30, 30), Color.White);
        }

        int titleX = this.xPositionOnScreen + (logo is not null ? 70 : 22);
        b.DrawString(Game1.smallFont, this._i18n.Get("mod.title"), new Vector2(titleX, this.yPositionOnScreen + 10), UITheme.TextPrimary);
        b.DrawString(Game1.smallFont, this._i18n.Get("mod.subtitle"), new Vector2(titleX, this.yPositionOnScreen + 32), UITheme.TextSecondary);

        int mx = Game1.getMouseX();
        int my = Game1.getMouseY();
        UIHelpers.DrawButton(b, this._refreshButton, this._i18n.Get("ui.refresh"), this._refreshButton.Contains(mx, my));
        UIHelpers.DrawButton(b, this._closeButton, this._i18n.Get("ui.close"), this._closeButton.Contains(mx, my), isPrimary: true);

        int totalQty = this._manager.AllAggregatedItems.Sum(i => i.TotalQuantity);
        this._sidebar.Draw(
            b,
            this._activeScope,
            scope => scope == SidebarScope.AllItems ? this._manager.AllAggregatedItems.Count : this._manager.GetContainersForScope(scope).Count,
            totalQty);

        this._searchBar.Draw(b);
        UIHelpers.DrawButton(
            b,
            this._categoryButton,
            this._i18n.GetCategoryName(this._activeCategory),
            this._categoryButton.Contains(mx, my),
            isActive: this._activeCategory != StorageCategory.All);
        UIHelpers.DrawButton(b, this._sortButton, this._i18n.GetSortName(this._sortMode), this._sortButton.Contains(mx, my));

        // Painel central único envolvendo grade + paginação
        UIHelpers.DrawRoundedPanel(b, this._gridPanelBounds, UITheme.Surface, UITheme.Border, UITheme.RadiusPanel, 1);
        b.Draw(Game1.staminaRect, new Rectangle(this._gridPanelBounds.X + 10, this._gridPanelBounds.Bottom - 48, this._gridPanelBounds.Width - 20, 1), UITheme.BorderSubtle);

        this._itemGrid.Draw(b, this._selectedItem?.GroupKey, this._manager.Config.ShowItemIcons, this._manager.Config.ShowTotalQuantity);

        UIHelpers.DrawButton(b, this._prevPageButton, this._i18n.Get("ui.prev_page"), this._prevPageButton.Contains(mx, my));
        UIHelpers.DrawButton(b, this._nextPageButton, this._i18n.Get("ui.next_page"), this._nextPageButton.Contains(mx, my));

        // Texto de paginação centralizado entre os dois botões (sem nunca sobrepor!)
        string countLabel = this._i18n.Get("ui.items_count", new { count = this._filteredItems.Count });
        string pageLabel = this._i18n.Get("ui.page_indicator", new { current = this._currentPage + 1, total = this.GetTotalPages() });
        string combined = $"{countLabel}  ·  {pageLabel}";
        float midSpace = this._nextPageButton.X - this._prevPageButton.Right - 16;
        string displayFooter = UIHelpers.Truncate(Game1.smallFont, combined, midSpace);
        Vector2 fSize = Game1.smallFont.MeasureString(displayFooter);
        b.DrawString(
            Game1.smallFont,
            displayFooter,
            new Vector2(this._prevPageButton.Right + 8 + (midSpace - fSize.X) / 2f, this._prevPageButton.Y + 7),
            UITheme.TextSecondary);

        if (this._manager.Config.ShowItemDetails)
            this._detailsPanel.Draw(b, this._selectedItem, this._manager.Containers);

        if (this._itemGrid.HoveredItem is not null)
            TooltipRenderer.DrawItemTooltip(b, this._itemGrid.HoveredItem, this._i18n);

        this.drawMouse(b);
    }
}