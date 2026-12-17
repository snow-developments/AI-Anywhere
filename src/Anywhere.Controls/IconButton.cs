using System.ComponentModel;
using Anywhere.Design;

namespace Anywhere.Controls;

/// <summary>32px square icon button (6px radius, hover fill); with <see cref="Round"/> it is the accent circle used for Send and Stop.</summary>
public sealed class IconButton : D2DControl {
  private bool hover;
  private bool pressed;

  public IconButton() {
    SetStyle(ControlStyles.Selectable | ControlStyles.StandardClick, true);
    Size = new Size(32, 32);
    Cursor = Cursors.Hand;
    TabStop = true;
  }

  private readonly ToolTip tip = new();
  private string toolTipText = string.Empty;

  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public Glyph Glyph { get; set; }

  /// <summary>Tooltip naming the action; icon-only buttons always set one.</summary>
  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public string ToolTipText {
    get => toolTipText;
    set {
      toolTipText = value;
      tip.SetToolTip(this, value);
      AccessibleName = value;
    }
  }

  protected override void OnGotFocus(EventArgs e) {
    Invalidate();
    base.OnGotFocus(e);
  }

  protected override void OnLostFocus(EventArgs e) {
    Invalidate();
    base.OnLostFocus(e);
  }

  protected override void Dispose(bool disposing) {
    if (disposing) tip.Dispose();
    base.Dispose(disposing);
  }

  /// <summary>Filled accent circle with dark ink instead of a ghost square.</summary>
  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public bool Round { get; set; }

  protected override void OnMouseEnter(EventArgs e) {
    hover = true;
    Invalidate();
    base.OnMouseEnter(e);
  }

  protected override void OnMouseLeave(EventArgs e) {
    hover = false;
    pressed = false;
    Invalidate();
    base.OnMouseLeave(e);
  }

  protected override void OnMouseDown(MouseEventArgs e) {
    pressed = true;
    Invalidate();
    base.OnMouseDown(e);
  }

  protected override void OnMouseUp(MouseEventArgs e) {
    pressed = false;
    Invalidate();
    base.OnMouseUp(e);
  }

  protected override void OnKeyDown(KeyEventArgs e) {
    if (e.KeyCode is Keys.Space or Keys.Enter) {
      e.Handled = true;
      OnClick(EventArgs.Empty);
    }
    base.OnKeyDown(e);
  }

  protected override void OnEnabledChanged(EventArgs e) {
    Invalidate();
    base.OnEnabledChanged(e);
  }

  protected override void Render(D2DCanvas canvas, Rectangle bounds) {
    var rect = new RectangleF(0, 0, bounds.Width, bounds.Height);
    var center = new PointF(bounds.Width / 2f, bounds.Height / 2f);
    if (Round) {
      var fill = !Enabled ? Colors.Selected : pressed ? Color.FromArgb(0x9d, 0x86, 0xc9) : hover ? Color.FromArgb(0xc9, 0xb5, 0xec) : Colors.Accent;
      canvas.FillRoundRect(rect, bounds.Width / 2f, fill);
      Glyphs.Draw(canvas, Glyph, center, Enabled ? Colors.OnAccent : Colors.Muted);
      return;
    }
    if (pressed) {
      canvas.FillRoundRect(rect, 6, Colors.Selected);
    } else if (hover) {
      canvas.FillRoundRect(rect, 6, Colors.Hover);
    }
    Glyphs.Draw(canvas, Glyph, center, Enabled ? Colors.Text : Colors.Muted);
    if (Focused && ShowFocusCues) canvas.StrokeRoundRect(rect, 6, Colors.Accent);
  }
}
