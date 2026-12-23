using Microsoft.Xna.Framework;

namespace FarmKeep.UI.Rendering;

/// <summary>Dark Stardew-compatible color palette and spacing tokens for MonoGame SpriteBatch rendering.</summary>
public static class UITheme
{
    public static readonly Color Backdrop = new(14, 11, 9, 175);
    public static readonly Color Surface = new(27, 22, 18, 250);
    public static readonly Color SurfaceElevated = new(38, 31, 25, 255);
    public static readonly Color SurfaceHover = new(54, 44, 34, 255);
    public static readonly Color Border = new(78, 63, 47, 255);
    public static readonly Color BorderSubtle = new(56, 45, 34, 255);
    public static readonly Color Accent = new(217, 146, 38, 255);
    public static readonly Color AccentSoft = new(217, 146, 38, 48);
    public static readonly Color TextPrimary = new(245, 238, 226, 255);
    public static readonly Color TextSecondary = new(184, 169, 148, 255);
    public static readonly Color TextMuted = new(138, 124, 105, 255);
    public static readonly Color Success = new(116, 185, 110, 255);
    public static readonly Color Warning = new(224, 159, 62, 255);
    public static readonly Color Danger = new(214, 92, 76, 255);

    public const int OuterPadding = 16;
    public const int SidebarWidth = 228;
    public const int DetailsWidth = 310;
    public const int HeaderHeight = 52;
    public const int SlotSize = 72;
    public const int SlotGap = 8;
}
