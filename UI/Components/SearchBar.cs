using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;
using FarmKeep.UI.Rendering;

namespace FarmKeep.UI.Components;

/// <summary>Wraps Stardew Valley's native TextBox for global item search.</summary>
public sealed class SearchBar
{
    private readonly TextBox _textBox;
    private readonly string _placeholder;
    private string _lastValue = string.Empty;

    public Rectangle Bounds { get; private set; }
    public string Text => this._textBox.Text ?? string.Empty;

    public SearchBar(string placeholder)
    {
        this._placeholder = placeholder;
        this._textBox = new TextBox(
            Game1.content.Load<Texture2D>("LooseSprites\\textBox"),
            null,
            Game1.smallFont,
            Color.White)
        {
            Text = string.Empty,
            limitWidth = true
        };
    }

    public void UpdateLayout(Rectangle bounds)
    {
        this.Bounds = bounds;
        this._textBox.X = bounds.X;
        this._textBox.Y = bounds.Y;
        this._textBox.Width = bounds.Width;
        this._textBox.Height = bounds.Height;
    }

    public bool HandleClick(int x, int y)
    {
        bool inside = this.Bounds.Contains(x, y);
        this._textBox.Selected = inside;
        return inside;
    }

    public bool ConsumeChanged(out string newValue)
    {
        string current = this.Text;
        if (current != this._lastValue)
        {
            this._lastValue = current;
            newValue = current;
            return true;
        }
        newValue = current;
        return false;
    }

    public void Clear()
    {
        this._textBox.Text = string.Empty;
        this._lastValue = string.Empty;
    }

    public void Draw(SpriteBatch b)
    {
        Color border = this._textBox.Selected ? UITheme.Accent : UITheme.Border;
        UIHelpers.DrawPanel(b, this.Bounds, UITheme.SurfaceElevated, border, 1);

        string display = string.IsNullOrEmpty(this.Text) ? this._placeholder : this.Text;
        Color color = string.IsNullOrEmpty(this.Text) ? UITheme.TextMuted : UITheme.TextPrimary;
        string clipped = UIHelpers.Truncate(Game1.smallFont, display, this.Bounds.Width - 20);
        b.DrawString(Game1.smallFont, clipped, new Vector2(this.Bounds.X + 10, this.Bounds.Y + 9), color);
    }
}
