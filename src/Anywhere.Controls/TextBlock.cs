using System.Diagnostics.CodeAnalysis;
using Anywhere.Design;

namespace Anywhere.Controls;

/// <summary>Single-line static text painted with DirectWrite, replacing <see cref="Label"/> in the dark UI.</summary>
public sealed class TextBlock : D2DControl {
  public TextBlock() {
    Font = Typography.Ui(13);
    ForeColor = Colors.Text;
    TabStop = false;
  }

  [AllowNull]
  public override string Text {
    get => base.Text;
    set {
      base.Text = value;
      Invalidate();
    }
  }

  protected override void OnForeColorChanged(EventArgs e) {
    base.OnForeColorChanged(e);
    Invalidate();
  }

  protected override void Render(D2DCanvas canvas, Rectangle bounds)
    => canvas.Text(Text, new RectangleF(0, 0, bounds.Width, bounds.Height), ForeColor, Font);
}
