using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using Anywhere.Design;

namespace Anywhere.Controls;

/// <summary>
/// Single-line input from the design canvas: 32px tall, 6px radius, 1px border
/// that turns accent on focus, 10px inline padding. The frame is Direct2D; the
/// text editing is a borderless native <see cref="TextBox"/> inside it.
/// </summary>
public sealed class RoundedTextBox : D2DControl {
  private readonly TextBox inner = new() {
    BorderStyle = BorderStyle.None,
  };

  public RoundedTextBox() {
    Font = Typography.Ui(13);
    Height = 32;
    inner.Font = Font;
    inner.BackColor = Colors.Surface;
    inner.ForeColor = Colors.Text;
    inner.GotFocus += (_, _) => Invalidate();
    inner.LostFocus += (_, _) => Invalidate();
    inner.TextChanged += (_, e) => OnTextChanged(e);
    Controls.Add(inner);
    TabStop = false;
  }

  [AllowNull]
  public override string Text {
    get => inner.Text;
    set => inner.Text = value;
  }

  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public bool ReadOnly {
    get => inner.ReadOnly;
    set => inner.ReadOnly = value;
  }

  public TextBox Input => inner;

  public void Clear() => inner.Clear();

  protected override void OnLayout(LayoutEventArgs levent) {
    base.OnLayout(levent);
    inner.Width = Math.Max(0, Width - 20);
    inner.Location = new Point(10, (Height - inner.Height) / 2);
  }

  protected override void OnFontChanged(EventArgs e) {
    base.OnFontChanged(e);
    inner.Font = Font;
    PerformLayout();
  }

  protected override void Render(D2DCanvas canvas, Rectangle bounds) {
    var rect = new RectangleF(0, 0, bounds.Width, bounds.Height);
    canvas.FillRoundRect(rect, 6, Colors.Surface);
    canvas.StrokeRoundRect(rect, 6, inner.Focused ? Colors.Accent : Colors.Border);
  }

  protected override void OnMouseDown(MouseEventArgs e) {
    inner.Focus();
    base.OnMouseDown(e);
  }
}
