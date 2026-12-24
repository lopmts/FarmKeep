using Microsoft.Xna.Framework;

namespace FarmKeep.UI.Rendering;

/// <summary>Paleta quente arredondada estilo Stardew / madeira escura e âmbar.</summary>
public static class UITheme
{
    public static readonly Color Backdrop = new(12, 8, 5, 195);
    public static readonly Color WindowBg = new(28, 21, 16, 252);
    public static readonly Color WindowBorderOuter = new(184, 124, 50, 255);

    public static readonly Color Surface = new(34, 26, 20, 248);
    public static readonly Color SurfaceElevated = new(44, 34, 27, 255);
    public static readonly Color SurfaceSlot = new(45, 36, 28, 255);
    public static readonly Color SurfaceHover = new(61, 48, 36, 255);
    public static readonly Color SurfaceSelected = new(71, 54, 35, 255);

    public static readonly Color Border = new(85, 66, 48, 255);
    public static readonly Color BorderSubtle = new(61, 48, 36, 255);

    public static readonly Color Accent = new(243, 178, 62, 255);
    public static readonly Color AccentHover = new(248, 196, 94, 255);
    public static readonly Color AccentDarkText = new(33, 21, 10, 255);
    public static readonly Color AccentSoft = new(62, 46, 26, 255);
    public static readonly Color CloseOrange = new(215, 120, 42, 255);

    public static readonly Color TextPrimary = new(251, 244, 232, 255);
    public static readonly Color TextSecondary = new(203, 185, 159, 255);
    public static readonly Color TextMuted = new(155, 136, 112, 255);

    public static readonly Color Success = new(121, 196, 114, 255);
    public static readonly Color Warning = new(235, 165, 66, 255);
    public static readonly Color Danger = new(226, 106, 90, 255);

    public const int OuterPadding = 16;
    public const int PanelGap = 14;
    public const int SidebarWidth = 264;
    public const int DetailsWidth = 324;
    public const int HeaderHeight = 64;
    public const int SlotSize = 78;
    public const int SlotGap = 10;

    public const int RadiusWindow = 20;
    public const int RadiusPanel = 14;
    public const int RadiusControl = 10;
    public const int RadiusSlot = 12;
}