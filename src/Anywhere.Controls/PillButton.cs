using System.ComponentModel;
using Anywhere.Design;

namespace Anywhere.Controls;

/// <summary>Fully rounded 30px chip: optional leading icon, 13px label, optional chevron. Used for the agent, model and folder pills and the suggestion chips.</summary>
public sealed class PillButton : D2DControl {
  private const int pad = 12;
  private Glyph leading;
  private bool chevron;
  private bool muted;
  private int maxWidth = 360;
  private bool hover;
  private bool pressed;

  public PillButton() {
    SetStyle(ControlStyles.Selectable | ControlStyles.StandardClick, true);
    Font = Typography.Ui(13);
    Height = 30;
    Cursor = Cursors.Hand;
    TabStop = true;
    AutoSize = true;
  }

  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public Glyph Leading {
    get => leading;
    set {
      if (leading == value) return;
      leading = value;
      Refit();
    }
  }

  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public bool Chevron {
    get => chevron;
    set {
      if (chevron == value) return;
      chevron = value;
      Refit();
    }
  }

  /// <summary>Muted text, for the folder path.</summary>
  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public bool Muted {
    get => muted;
    set {
      if (muted == value) return;
      muted = value;
      Invalidate();
    }
  }

  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public int MaxWidth {
    get => maxWidth;
    set {
      if (maxWidth == value) return;
      maxWidth = value;
      Refit();
    }
  }

  public override Size GetPreferredSize(Size proposedSize) {
    var text = (int)Math.Ceiling(D2DCanvas.Shared.Measure(Text, Font).Width);
    var width = (pad * 2) + text + (Leading != Glyph.None ? 22 : 0) + (Chevron ? 18 : 0);
    return new Size(Math.Min(width, MaxWidth), Height);
  }

  private void Refit() {
    if (AutoSize) Size = GetPreferredSize(Size.Empty);
    Invalidate();
  }

  protected override void OnTextChanged(EventArgs e) {
    base.OnTextChanged(e);
    Refit();
  }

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

  protected override void OnGotFocus(EventArgs e) {
    Invalidate();
    base.OnGotFocus(e);
  }

  protected override void OnLostFocus(EventArgs e) {
    Invalidate();
    base.OnLostFocus(e);
  }

  protected override void Render(D2DCanvas canvas, Rectangle bounds) {
    var rect = new RectangleF(0, 0, bounds.Width, bounds.Height);
    var radius = bounds.Height / 2f;
    if (pressed) {
      canvas.FillRoundRect(rect, radius, Colors.Selected);
    } else if (hover) {
      canvas.FillRoundRect(rect, radius, Colors.Hover);
    }
    canvas.StrokeRoundRect(rect, radius, Focused && ShowFocusCues ? Colors.Accent : Colors.Border);

    var ink = Muted ? Colors.Muted : Colors.Text;
    var x = (float)pad;
    if (Leading != Glyph.None) {
      Glyphs.Draw(canvas, Leading, new PointF(x + 8, bounds.Height / 2f), ink);
      x += 22;
    }
    var right = bounds.Width - pad - (Chevron ? 18 : 0);
    canvas.Text(Text, new RectangleF(x, 0, Math.Max(0, right - x), bounds.Height), ink, Font);
    if (Chevron) Glyphs.Draw(canvas, Glyph.ChevronDown, new PointF(bounds.Width - pad - 3, bounds.Height / 2f), Colors.Muted);
  }
}
