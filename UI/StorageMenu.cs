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
using StorageContainer = FarmKeep.Models.StorageContainer;
namespace FarmKeep.UI;

/// <summary>Menu principal arredondado do FarmKeep com abas de Itens, Recipientes e Configurações.</summary>
public sealed class StorageMenu : IClickableMenu
{
    public enum MenuTab { Items, Containers, Settings }

    private readonly StorageManager _manager;
    private readonly LocalizationService _i18n;
    private readonly string _modDirectory;
    private readonly Sidebar _sidebar;
    private readonly SearchBar _searchBar;
    private readonly ItemGrid _itemGrid;
    private readonly ItemDetailsPanel _detailsPanel;
    private readonly ContainersPanel _containersPanel;
    private readonly SettingsPanel _settingsPanel;

    private MenuTab _activeTab = MenuTab.Items;
    private string? _focusedContainerId;

    private SidebarScope _activeScope = SidebarScope.AllItems;
    private StorageCategory _activeCategory = StorageCategory.All;
    private InventorySortMode _sortMode = InventorySortMode.QuantityDesc;
    private string _searchQuery = string.Empty;
    private int _currentPage;
    private StoredItem? _selectedItem;
    private IReadOnlyList<StoredItem> _filteredItems = Array.Empty<StoredItem>();

    private Rectangle _tabItemsBtn;
    private Rectangle _tabContainersBtn;
    private Rectangle _tabSettingsBtn;
    private Rectangle _focusedBannerBounds;
    private Rectangle _backToAllBtn;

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
        this._containersPanel = new ContainersPanel(i18n, modDirectory);
        this._settingsPanel = new SettingsPanel(i18n);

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

    private string T(string key, string fallback)
    {
        string value = this._i18n.Get(key);
        return string.IsNullOrWhiteSpace(value)
            || value == key
            || value.StartsWith("(no translation", StringComparison.OrdinalIgnoreCase)
            ? fallback
            : value;
    }

    private bool IsShowingFavoriteCards =>
    this._activeTab == MenuTab.Items
    && this._activeScope == SidebarScope.Favorites
    && this._focusedContainerId is null;

    private IReadOnlyList<StorageContainer> GetActiveContainersForPanel() =>
        this.IsShowingFavoriteCards
            ? this._manager.Containers.Where(c => c.Metadata.IsFavorite).ToList()
            : this._manager.Containers;

    private void RecalculateLayout()
    {
        this.width = Math.Clamp(Game1.uiViewport.Width - 48, 860, 1380);
        this.height = Math.Clamp(Game1.uiViewport.Height - 48, 560, 820);
        this.xPositionOnScreen = (Game1.uiViewport.Width - this.width) / 2;
        this.yPositionOnScreen = (Game1.uiViewport.Height - this.height) / 2;

        int pad = UITheme.OuterPadding;
        int gap = UITheme.PanelGap;
        int headerBtnY = this.yPositionOnScreen + (UITheme.HeaderHeight - 36) / 2;

        // Botões do topo direito medidos dinamicamente
        string closeLabel = this.T("ui.close", "Fechar");
        string refreshLabel = this.T("ui.refresh", "Atualizar");
        int closeW = Math.Clamp((int)Game1.smallFont.MeasureString(closeLabel).X + 28, 86, 132);
        int refreshW = Math.Clamp((int)Game1.smallFont.MeasureString(refreshLabel).X + 28, 96, 148);
        this._closeButton = new Rectangle(this.xPositionOnScreen + this.width - pad - closeW, headerBtnY, closeW, 36);
        this._refreshButton = new Rectangle(this._closeButton.X - 8 - refreshW, headerBtnY, refreshW, 36);

        // Abas do cabeçalho centralizadas entre título e Atualizar/Fechar
        string tabItemsLabel = this.T("ui.tab_items", "Itens");
        string tabContainersLabel = this.T("ui.tab_containers", "Recipientes");
        string tabSettingsLabel = this.T("ui.tab_settings", "Config.");

        int tabItemsW = Math.Clamp((int)Game1.smallFont.MeasureString(tabItemsLabel).X + 28, 76, 120);
        int tabContainersW = Math.Clamp((int)Game1.smallFont.MeasureString(tabContainersLabel).X + 28, 108, 168);
        int tabSettingsW = Math.Clamp((int)Game1.smallFont.MeasureString(tabSettingsLabel).X + 28, 86, 142);

        int titleMinRight = this.xPositionOnScreen + 275;
        int tabsMaxRight = this._refreshButton.X - 16;
        int availTabsW = Math.Max(220, tabsMaxRight - titleMinRight);
        int tabGap = 6;
        int totalTabsW = tabItemsW + tabContainersW + tabSettingsW + tabGap * 2;

        if (totalTabsW > availTabsW)
        {
            float scale = (availTabsW - tabGap * 2) / (float)(tabItemsW + tabContainersW + tabSettingsW);
            tabItemsW = Math.Max(64, (int)(tabItemsW * scale));
            tabContainersW = Math.Max(82, (int)(tabContainersW * scale));
            tabSettingsW = Math.Max(70, (int)(tabSettingsW * scale));
            totalTabsW = tabItemsW + tabContainersW + tabSettingsW + tabGap * 2;
        }

        int tabsStartX = titleMinRight + Math.Max(0, (availTabsW - totalTabsW) / 2);
        this._tabItemsBtn = new Rectangle(tabsStartX, headerBtnY, tabItemsW, 36);
        this._tabContainersBtn = new Rectangle(this._tabItemsBtn.Right + tabGap, headerBtnY, tabContainersW, 36);
        this._tabSettingsBtn = new Rectangle(this._tabContainersBtn.Right + tabGap, headerBtnY, tabSettingsW, 36);

        int contentY = this.yPositionOnScreen + UITheme.HeaderHeight + pad;
        int contentH = this.height - UITheme.HeaderHeight - pad * 2;

        Rectangle fullTabArea = new(this.xPositionOnScreen + pad, contentY, this.width - pad * 2, contentH);
        this._settingsPanel.UpdateLayout(fullTabArea, this._manager.Config);

        // Layout da aba Itens (sidebar)
        int sidebarW = Math.Clamp(this.width / 4, 248, 286);
        this._sidebar.UpdateLayout(new Rectangle(this.xPositionOnScreen + pad, contentY, sidebarW, contentH));

        Rectangle panelArea = this.IsShowingFavoriteCards
            ? new Rectangle(this._sidebar.Bounds.Right + gap, contentY, this.width - sidebarW - pad * 2 - gap, contentH)
            : fullTabArea;

        this._containersPanel.UpdateLayout(panelArea, this.GetActiveContainersForPanel());

        int detailsW = this._manager.Config.ShowItemDetails
            ? Math.Clamp(this.width / 4 + 24, 292, 340)
            : 0;
        int mainX = this._sidebar.Bounds.Right + gap;
        int mainW = this.width - sidebarW - detailsW - pad * 2 - gap * (detailsW > 0 ? 2 : 1);

        int itemsTopY = contentY;
        int itemsAreaH = contentH;

        if (this._focusedContainerId is not null)
        {
            const int bannerH = 40;
            this._focusedBannerBounds = new Rectangle(mainX, contentY, mainW, bannerH);
            string backLabel = this.T("ui.back_to_all", "Voltar");
            int backW = Math.Clamp((int)Game1.smallFont.MeasureString(backLabel).X + 26, 84, 150);
            this._backToAllBtn = new Rectangle(mainX + 6, contentY + 4, backW, bannerH - 8);
            itemsTopY += bannerH + 8;
            itemsAreaH -= bannerH + 8;
        }
        else
        {
            this._focusedBannerBounds = Rectangle.Empty;
            this._backToAllBtn = Rectangle.Empty;
        }

        const int toolbarH = 40;
        string catText = this._i18n.GetCategoryName(this._activeCategory);
        string sortText = this._i18n.GetSortName(this._sortMode);
        int categoryW = Math.Clamp((int)Game1.smallFont.MeasureString(catText).X + 28, 86, 158);
        int sortW = Math.Clamp((int)Game1.smallFont.MeasureString(sortText).X + 28, 138, 240);
        int searchW = Math.Max(130, mainW - categoryW - sortW - 16);

        this._searchBar.UpdateLayout(new Rectangle(mainX, itemsTopY, searchW, toolbarH));
        this._categoryButton = new Rectangle(this._searchBar.Bounds.Right + 8, itemsTopY, categoryW, toolbarH);
        this._sortButton = new Rectangle(this._categoryButton.Right + 8, itemsTopY, sortW, toolbarH);

        const int footerH = 48;
        int gridY = itemsTopY + toolbarH + 12;
        int gridPanelH = itemsAreaH - toolbarH - 12;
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
        SidebarScope effectiveScope = this._focusedContainerId is not null
            ? SidebarScope.AllItems
            : this._activeScope;

        var items = this._manager.GetFilteredItems(
            effectiveScope,
            this._searchQuery,
            this._activeCategory,
            this._sortMode);

        if (this._focusedContainerId is not null)
        {
            items = items
                .Where(i => i.Locations.Any(l => l.ContainerId == this._focusedContainerId))
                .ToList();
        }

        this._filteredItems = items;

        int totalPages = this.GetTotalPages();
        this._currentPage = Math.Clamp(this._currentPage, 0, Math.Max(0, totalPages - 1));

        if (this._selectedItem is not null)
            this._selectedItem = this._filteredItems.FirstOrDefault(i => i.GroupKey == this._selectedItem.GroupKey);

        this._itemGrid.UpdateLayout(
            new Rectangle(this._gridPanelBounds.X, this._gridPanelBounds.Y, this._gridPanelBounds.Width, this._gridPanelBounds.Height - 48),
            this.GetPageItems());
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

    private void OpenRenameDialog(StorageContainer container)
    {
        Game1.activeClickableMenu = new NamingMenu(
            newName =>
            {
                if (!string.IsNullOrWhiteSpace(newName))
                {
                    this._manager.RenameContainer(container.StableId, newName.Trim());
                    this._manager.RefreshNow();
                }

                this._manager.StateChanged -= this.OnStateChanged;
                this._manager.StateChanged += this.OnStateChanged;
                Game1.activeClickableMenu = this;
                this.RecalculateLayout();
                this.RefreshView();
            },
            this.T("ui.rename_container", "Renomear recipiente"),
            container.DisplayName);
    }

    public override void update(GameTime time)
    {
        base.update(time);
        if (this._activeTab == MenuTab.Items && this._searchBar.ConsumeChanged(out string newSearch))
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
            this.RecalculateLayout();
            this.RefreshView();
            Game1.playSound("shwip");
            return;
        }

        // Troca de abas
        if (this._tabItemsBtn.Contains(x, y))
        {
            this._activeTab = MenuTab.Items;
            this.RecalculateLayout();
            this.RefreshView();
            Game1.playSound("smallSelect");
            return;
        }

        if (this._tabContainersBtn.Contains(x, y))
        {
            this._activeTab = MenuTab.Containers;
            this.RecalculateLayout();
            Game1.playSound("smallSelect");
            return;
        }

        if (this._tabSettingsBtn.Contains(x, y))
        {
            this._activeTab = MenuTab.Settings;
            Game1.playSound("smallSelect");
            return;
        }

        // Aba Recipientes
        // Aba Recipientes
        if (this._activeTab == MenuTab.Containers)
        {
            var action = this._containersPanel.HandleClick(x, y, this._manager.Containers);
            if (action.HasValue)
            {
                StorageContainer container = action.Value.Container;
                string id = container.StableId;
                // Aba Recipientes
                if (this._activeTab == MenuTab.Containers)
                {
                    this.HandleContainersPanelClick(x, y);
                    return;
                }
            }
            return;
        }

        // Aba Configurações
        if (this._activeTab == MenuTab.Settings)
        {
            if (this._settingsPanel.HandleClick(x, y, this._manager.Config))
            {
                this._manager.SaveConfig();
                this.RecalculateLayout();
                this.RefreshView();
                Game1.playSound("drumkit6");
            }
            return;
        }

        // Aba Itens

        // Aba Itens — sidebar funciona mesmo quando estiver em Favoritos
        SidebarScope? clickedScope = this._sidebar.HandleClick(x, y);
        if (clickedScope.HasValue)
        {
            this._activeScope = clickedScope.Value;
            this._focusedContainerId = null;
            this._currentPage = 0;
            this.RecalculateLayout();
            this.RefreshView();
            Game1.playSound("smallSelect");
            return;
        }

        if (this.IsShowingFavoriteCards)
        {
            this.HandleContainersPanelClick(x, y);
            return;
        }


        if (this._focusedContainerId is not null && this._backToAllBtn.Contains(x, y))
        {
            this._focusedContainerId = null;
            this._currentPage = 0;
            this.RecalculateLayout();
            this.RefreshView();
            Game1.playSound("smallSelect");
            return;
        }

        if (this._sortButton.Contains(x, y))
        {
            var values = Enum.GetValues<InventorySortMode>();
            this._sortMode = values[((int)this._sortMode + 1) % values.Length];
            this.RecalculateLayout();
            this.RefreshView();
            Game1.playSound("smallSelect");
            return;
        }

        if (this._categoryButton.Contains(x, y))
        {
            var categories = Enum.GetValues<StorageCategory>();
            this._activeCategory = categories[((int)this._activeCategory + 1) % categories.Length];
            this._currentPage = 0;
            this.RecalculateLayout();
            this.RefreshView();
            Game1.playSound("smallSelect");
            return;
        }

        this._searchBar.HandleClick(x, y);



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


    private void HandleContainersPanelClick(int x, int y)
    {
        var action = this._containersPanel.HandleClick(x, y, this.GetActiveContainersForPanel());
        if (!action.HasValue)
            return;

        StorageContainer container = action.Value.Container;
        string id = container.StableId;

        switch (action.Value.Action)
        {
            case ContainerCardAction.ViewContents:
            case ContainerCardAction.Open:
                this._focusedContainerId = id;
                this._activeTab = MenuTab.Items;
                this._currentPage = 0;
                this.RecalculateLayout();
                this.RefreshView();
                Game1.playSound("smallSelect");
                break;

            case ContainerCardAction.Organize:
                this._manager.OrganizeContainer(id);
                this.RecalculateLayout();
                Game1.playSound("coin");
                break;

            case ContainerCardAction.Rename:
                this.OpenRenameDialog(container);
                break;

            case ContainerCardAction.ToggleFavorite:
            case ContainerCardAction.Favorite:
                this._manager.ToggleFavorite(id);
                this.RecalculateLayout();
                this.RefreshView();
                Game1.playSound("dwop");
                break;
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

        // Moldura principal arredondada
        Rectangle frame = new(this.xPositionOnScreen, this.yPositionOnScreen, this.width, this.height);
        UIHelpers.DrawRoundedPanel(b, frame, UITheme.WindowBg, UITheme.WindowBorderOuter, UITheme.RadiusWindow, 2);

        // Cabeçalho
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
        float maxTitleW = Math.Max(100, this._tabItemsBtn.X - titleX - 12);
        b.DrawString(Game1.smallFont, UIHelpers.Truncate(Game1.smallFont, this._i18n.Get("mod.title"), maxTitleW), new Vector2(titleX, this.yPositionOnScreen + 10), UITheme.TextPrimary);
        b.DrawString(Game1.smallFont, UIHelpers.Truncate(Game1.smallFont, this._i18n.Get("mod.subtitle"), maxTitleW), new Vector2(titleX, this.yPositionOnScreen + 32), UITheme.TextSecondary);

        int mx = Game1.getMouseX();
        int my = Game1.getMouseY();

        // Abas
        UIHelpers.DrawButton(b, this._tabItemsBtn, this.T("ui.tab_items", "Itens"), this._tabItemsBtn.Contains(mx, my), isActive: this._activeTab == MenuTab.Items);
        UIHelpers.DrawButton(b, this._tabContainersBtn, this.T("ui.tab_containers", "Recipientes"), this._tabContainersBtn.Contains(mx, my), isActive: this._activeTab == MenuTab.Containers);
        UIHelpers.DrawButton(b, this._tabSettingsBtn, this.T("ui.tab_settings", "Config."), this._tabSettingsBtn.Contains(mx, my), isActive: this._activeTab == MenuTab.Settings);

        // Atualizar / Fechar
        UIHelpers.DrawButton(b, this._refreshButton, this.T("ui.refresh", "Atualizar"), this._refreshButton.Contains(mx, my));
        UIHelpers.DrawButton(b, this._closeButton, this.T("ui.close", "Fechar"), this._closeButton.Contains(mx, my), isPrimary: true);

        // Conteúdo por aba
        if (this._activeTab == MenuTab.Containers)
        {
            this._containersPanel.Draw(b, this._manager.Containers);
            this.drawMouse(b);
            return;
        }

        if (this._activeTab == MenuTab.Settings)
        {
            this._settingsPanel.Draw(b, this._manager.Config);
            this.drawMouse(b);
            return;
        }


        // Aba Itens
        int totalQty = this._manager.AllAggregatedItems.Sum(i => i.TotalQuantity);
        this._sidebar.Draw(
            b,
            this._focusedContainerId is null ? this._activeScope : SidebarScope.AllItems,
            scope => scope == SidebarScope.AllItems ? this._manager.AllAggregatedItems.Count : this._manager.GetContainersForScope(scope).Count,
            totalQty);

        if (this.IsShowingFavoriteCards)
        {
            this._containersPanel.Draw(b, this.GetActiveContainersForPanel(), "Recipientes Favoritos");
            this.drawMouse(b);
            return;
        }

        if (this._focusedContainerId is not null)
        {
            UIHelpers.DrawRoundedPanel(b, this._focusedBannerBounds, UITheme.SurfaceElevated, UITheme.Border, UITheme.RadiusPanel, 1);
            UIHelpers.DrawButton(b, this._backToAllBtn, this.T("ui.back_to_all", "Voltar"), this._backToAllBtn.Contains(mx, my));

            StorageContainer? focused = this._manager.Containers.FirstOrDefault(c => c.StableId == this._focusedContainerId);
            string infoText = focused is not null
               ? $"{focused.DisplayName}  ·  {focused.StableId}  ·  {focused.LocationName} ({this._filteredItems.Count}/{focused.Capacity})"
                : this._focusedContainerId;

            float infoMaxW = Math.Max(60, this._focusedBannerBounds.Right - this._backToAllBtn.Right - 24);
            string infoDisplay = UIHelpers.Truncate(Game1.smallFont, infoText, infoMaxW);
            b.DrawString(Game1.smallFont, infoDisplay, new Vector2(this._backToAllBtn.Right + 12, this._focusedBannerBounds.Y + 10), UITheme.TextPrimary);
        }


        this._searchBar.Draw(b);
        UIHelpers.DrawButton(
            b,
            this._categoryButton,
            this._i18n.GetCategoryName(this._activeCategory),
            this._categoryButton.Contains(mx, my),
            isActive: this._activeCategory != StorageCategory.All);
        UIHelpers.DrawButton(b, this._sortButton, this._i18n.GetSortName(this._sortMode), this._sortButton.Contains(mx, my));

        UIHelpers.DrawRoundedPanel(b, this._gridPanelBounds, UITheme.Surface, UITheme.Border, UITheme.RadiusPanel, 1);
        b.Draw(Game1.staminaRect, new Rectangle(this._gridPanelBounds.X + 10, this._gridPanelBounds.Bottom - 48, this._gridPanelBounds.Width - 20, 1), UITheme.BorderSubtle);

        this._itemGrid.Draw(b, this._selectedItem?.GroupKey, this._manager.Config.ShowItemIcons, this._manager.Config.ShowTotalQuantity);

        UIHelpers.DrawButton(b, this._prevPageButton, this._i18n.Get("ui.prev_page"), this._prevPageButton.Contains(mx, my));
        UIHelpers.DrawButton(b, this._nextPageButton, this._i18n.Get("ui.next_page"), this._nextPageButton.Contains(mx, my));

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