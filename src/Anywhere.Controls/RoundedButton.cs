using System.ComponentModel;
using Anywhere.Design;

namespace Anywhere.Controls;

public enum ButtonLook {
  Outline,
  Accent,

  /// <summary>Muted underlined text with no fill or border.</summary>
  Link,

  /// <summary>Outline in the danger color (Deny).</summary>
  Danger,

  /// <summary>Solid green fill (Allow Once).</summary>
  Success,
}

/// <summary>
/// Rounded-rectangle button from the design canvas: 6px radius, outlined or
/// violet accent, padded inline so it sizes to its text. Painted with Direct2D.
/// </summary>
public sealed class RoundedButton : D2DControl, IButtonControl {
  private bool hover;
  private bool pressed;

  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public ButtonLook Look { get; set; } = ButtonLook.Outline;

  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public int Radius { get; set; } = 6;

  /// <summary>Horizontal padding on each side of the text, in pixels.</summary>
  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public int InlinePadding { get; set; } = 14;

  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public DialogResult DialogResult { get; set; }

  public RoundedButton() {
    SetStyle(ControlStyles.Selectable | ControlStyles.StandardClick, true);
    Font = Typography.Ui(13);
    Height = 32;
    AutoSize = true;
    Cursor = Cursors.Hand;
    Margin = new Padding(0);
    TabStop = true;
  }

  public void NotifyDefault(bool value) => Invalidate();

  public void PerformClick() {
    if (Enabled) OnClick(EventArgs.Empty);
  }

  protected override void OnClick(EventArgs e) {
    if (DialogResult != DialogResult.None && FindForm() is { } form) form.DialogResult = DialogResult;
    base.OnClick(e);
  }

  private Font TextFont() => Look switch {
    ButtonLook.Accent or ButtonLook.Success => new Font(Font, FontStyle.Bold),
    ButtonLook.Link => new Font(Font, FontStyle.Underline),
    _ => new Font(Font, FontStyle.Regular),
  };

  public override Size GetPreferredSize(Size proposedSize) {
    using var font = TextFont();
    var text = D2DCanvas.Shared.Measure(Text, font);
    var padding = Look == ButtonLook.Link ? 0 : InlinePadding;
    return new Size((int)Math.Ceiling(text.Width) + (padding * 2) + 2, Height);
  }

  protected override void OnTextChanged(EventArgs e) {
    base.OnTextChanged(e);
    Invalidate();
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
    if (e.Button == MouseButtons.Left) {
      pressed = true;
      Focus();
      Invalidate();
    }
    base.OnMouseDown(e);
  }

  protected override void OnMouseUp(MouseEventArgs e) {
    var wasPressed = pressed;
    pressed = false;
    Invalidate();
    base.OnMouseUp(e);
    if (wasPressed && ClientRectangle.Contains(e.Location)) PerformClick();
  }

  protected override void OnKeyDown(KeyEventArgs e) {
    if (e.KeyCode == Keys.Space) {
      e.Handled = true;
      PerformClick();
    }
    base.OnKeyDown(e);
  }

  protected override void OnEnabledChanged(EventArgs e) {
    Invalidate();
    base.OnEnabledChanged(e);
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
    using var font = TextFont();
    var rect = new RectangleF(0, 0, bounds.Width, bounds.Height);

    if (Look == ButtonLook.Link) {
      var linkColor = Enabled ? (hover ? Colors.Text : Colors.Muted) : Blend(Colors.Muted, Colors.Background, 0.5f);
      canvas.Text(Text, rect, linkColor, font);
      return;
    }

    var solid = Look is ButtonLook.Accent or ButtonLook.Success;
    var solidColor = Look == ButtonLook.Success ? Colors.Success : Colors.Accent;
    var accent = solid;
    var fill = solid
      ? (pressed ? Blend(solidColor, Colors.Background, 0.15f) : hover ? Blend(solidColor, Color.White, 0.12f) : solidColor)
      : (pressed ? Colors.Selected : hover ? Colors.Hover : Color.Transparent);
    var textColor = solid ? Colors.OnAccent : Look == ButtonLook.Danger ? Colors.Danger : Colors.Text;
    var border = solid ? solidColor : Look == ButtonLook.Danger ? Colors.Danger : Colors.Border;
    if (!Enabled) {
      fill = solid ? Blend(solidColor, Colors.Background, 0.55f) : Color.Transparent;
      textColor = solid ? Blend(Colors.OnAccent, Colors.Background, 0.3f) : Colors.Muted;
      border = solid ? fill : Blend(Colors.Border, Colors.Background, 0.5f);
    }

    if (fill != Color.Transparent) canvas.FillRoundRect(rect, Radius, fill);
    canvas.StrokeRoundRect(rect, Radius, border);
    if (Focused && ShowFocusCues) canvas.StrokeRoundRect(RectangleF.Inflate(rect, -2, -2), Math.Max(0, Radius - 2), Colors.Text);
    canvas.Text(Text, rect, textColor, font, TextAlign.Center);
  }

  private static Color Blend(Color from, Color to, float amount) => Color.FromArgb(
    (int)(from.R + ((to.R - from.R) * amount)),
    (int)(from.G + ((to.G - from.G) * amount)),
    (int)(from.B + ((to.B - from.B) * amount)));
}
