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
using StardewModdingAPI;

namespace FarmKeep.UI;

/// <summary>Main FarmKeep native Stardew Valley IClickableMenu.</summary>
public sealed class StorageMenu : IClickableMenu
{
    private readonly StorageManager _manager;
    private readonly LocalizationService _i18n;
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

    private Rectangle _closeButton;
    private Rectangle _refreshButton;
    private Rectangle _categoryButton;
    private Rectangle _sortButton;
    private Rectangle _prevPageButton;
    private Rectangle _nextPageButton;

    public StorageMenu(StorageManager manager, LocalizationService i18n)
        : base(0, 0, Math.Min(1220, Game1.uiViewport.Width - 64), Math.Min(760, Game1.uiViewport.Height - 64), showUpperRightCloseButton: false)
    {
        this._manager = manager;
        this._i18n = i18n;
        this._sidebar = new Sidebar(i18n);
        this._searchBar = new SearchBar(i18n.Get("ui.search_placeholder"));
        this._itemGrid = new ItemGrid(i18n);
        this._detailsPanel = new ItemDetailsPanel(i18n);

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
        this.width = Math.Clamp(Game1.uiViewport.Width - 64, 720, 1400);
        this.height = Math.Clamp(Game1.uiViewport.Height - 64, 480, 860);
        this.xPositionOnScreen = (Game1.uiViewport.Width - this.width) / 2;
        this.yPositionOnScreen = (Game1.uiViewport.Height - this.height) / 2;

        int pad = UITheme.OuterPadding;
        int contentY = this.yPositionOnScreen + UITheme.HeaderHeight + pad;
        int contentH = this.height - UITheme.HeaderHeight - pad * 2;

        this._closeButton = new Rectangle(this.xPositionOnScreen + this.width - 96, this.yPositionOnScreen + 10, 80, 32);
        this._refreshButton = new Rectangle(this._closeButton.X - 102, this.yPositionOnScreen + 10, 94, 32);

        int toolbarHeight = 38;
        int sidebarWidth = Math.Min(UITheme.SidebarWidth, Math.Max(170, this.width / 5));
        this._sidebar.UpdateLayout(new Rectangle(this.xPositionOnScreen + pad, contentY + toolbarHeight + 10, sidebarWidth, contentH - toolbarHeight - 10));

        int detailsW = this._manager.Config.ShowItemDetails ? Math.Min(UITheme.DetailsWidth, Math.Max(200, this.width / 4)) : 0;
        int mainX = this._sidebar.Bounds.Right + pad;
        int mainW = this.width - sidebarWidth - detailsW - pad * (detailsW > 0 ? 4 : 3);

        int sortWidth = Math.Min(156, Math.Max(94, mainW / 4));
        int categoryWidth = Math.Min(112, Math.Max(74, mainW / 6));
        int searchWidth = mainW - sortWidth - categoryWidth - 16;
        this._searchBar.UpdateLayout(new Rectangle(mainX, contentY, searchWidth, toolbarHeight));
        this._categoryButton = new Rectangle(this._searchBar.Bounds.Right + 8, contentY, categoryWidth, toolbarHeight);
        this._sortButton = new Rectangle(this._categoryButton.Right + 8, contentY, sortWidth, toolbarHeight);

        int footerH = 40;
        int gridY = contentY + toolbarHeight + 10;
        int gridH = contentH - toolbarHeight - 10 - footerH;
        this._itemGrid.UpdateLayout(new Rectangle(mainX, gridY, mainW, gridH), this.GetPageItems());

        this._prevPageButton = new Rectangle(mainX, contentY + contentH - 32, 92, 32);
        this._nextPageButton = new Rectangle(mainX + mainW - 92, contentY + contentH - 32, 92, 32);

        if (detailsW > 0)
        {
            this._detailsPanel.UpdateLayout(new Rectangle(mainX + mainW + pad, gridY, detailsW, gridH));
        }
    }

    private void RefreshView()
    {
        this._filteredItems = this._manager.GetFilteredItems(this._activeScope, this._searchQuery, this._activeCategory, this._sortMode);
        int totalPages = this.GetTotalPages();
        this._currentPage = Math.Clamp(this._currentPage, 0, Math.Max(0, totalPages - 1));

        if (this._selectedItem is not null)
            this._selectedItem = this._filteredItems.FirstOrDefault(i => i.GroupKey == this._selectedItem.GroupKey);

        this._itemGrid.UpdateLayout(this._itemGrid.Bounds, this.GetPageItems());
    }

    private IReadOnlyList<StoredItem> GetPageItems()
    {
        int perPage = this._manager.Config.ItemsPerPage;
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
            if (action.HasValue && this._selectedItem is not null)
            {
                this._manager.RequestTransfer(action.Value.SourceId, action.Value.DestId, this._selectedItem, action.Value.Quantity);
                Game1.playSound("coin");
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

        Rectangle frame = new(this.xPositionOnScreen, this.yPositionOnScreen, this.width, this.height);
        UIHelpers.DrawPanel(b, frame, UITheme.Surface, UITheme.Border, 1);

        // Header bar
        Rectangle headerLine = new(this.xPositionOnScreen, this.yPositionOnScreen + UITheme.HeaderHeight, this.width, 1);
        b.Draw(Game1.staminaRect, headerLine, UITheme.BorderSubtle);
        b.DrawString(Game1.dialogueFont, this._i18n.Get("mod.title"), new Vector2(this.xPositionOnScreen + 22, this.yPositionOnScreen + 4), UITheme.TextPrimary);
        b.DrawString(Game1.smallFont, this._i18n.Get("mod.subtitle"), new Vector2(this.xPositionOnScreen + 24, this.yPositionOnScreen + 30), UITheme.TextSecondary);

        int mx = Game1.getMouseX();
        int my = Game1.getMouseY();
        UIHelpers.DrawButton(b, this._refreshButton, this._i18n.Get("ui.refresh"), this._refreshButton.Contains(mx, my));
        UIHelpers.DrawButton(b, this._closeButton, this._i18n.Get("ui.close"), this._closeButton.Contains(mx, my));

        this._sidebar.Draw(b, this._activeScope, scope =>
            scope == SidebarScope.AllItems ? this._manager.AllAggregatedItems.Count : this._manager.GetContainersForScope(scope).Count);

        this._searchBar.Draw(b);
        UIHelpers.DrawButton(
            b,
            this._categoryButton,
            this._i18n.GetCategoryName(this._activeCategory),
            this._categoryButton.Contains(mx, my),
            isActive: this._activeCategory != StorageCategory.All);
        UIHelpers.DrawButton(b, this._sortButton, this._i18n.GetSortName(this._sortMode), this._sortButton.Contains(mx, my));

        this._itemGrid.Draw(b, this._selectedItem?.GroupKey, this._manager.Config.ShowItemIcons, this._manager.Config.ShowTotalQuantity);

        UIHelpers.DrawButton(b, this._prevPageButton, this._i18n.Get("ui.prev_page"), this._prevPageButton.Contains(mx, my));
        UIHelpers.DrawButton(b, this._nextPageButton, this._i18n.Get("ui.next_page"), this._nextPageButton.Contains(mx, my));

        string pageLabel = this._i18n.Get("ui.page_indicator", new { current = this._currentPage + 1, total = this.GetTotalPages() });
        Vector2 pSize = Game1.smallFont.MeasureString(pageLabel);
        string countLabel = $"{this._filteredItems.Count:N0} {this._i18n.Get("nav.all_items").ToLowerInvariant()}";
        b.DrawString(
            Game1.smallFont,
            UIHelpers.Truncate(Game1.smallFont, countLabel, Math.Max(80, this._itemGrid.Bounds.Width - 220)),
            new Vector2(this._itemGrid.Bounds.X + 100, this._prevPageButton.Y + 7),
            UITheme.TextSecondary);
        b.DrawString(
            Game1.smallFont,
            pageLabel,
            new Vector2(this._itemGrid.Bounds.X + (this._itemGrid.Bounds.Width - pSize.X) / 2f, this._prevPageButton.Y + 7),
            UITheme.TextSecondary);

        if (this._manager.Config.ShowItemDetails)
            this._detailsPanel.Draw(b, this._selectedItem, this._manager.Containers);

        if (this._itemGrid.HoveredItem is not null)
            TooltipRenderer.DrawItemTooltip(b, this._itemGrid.HoveredItem, this._i18n);

        this.drawMouse(b);
    }
}
