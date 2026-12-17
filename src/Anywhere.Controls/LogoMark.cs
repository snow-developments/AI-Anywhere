using System.ComponentModel;
using Anywhere.Design;

namespace Anywhere.Controls;

/// <summary>Two overlapping rings plus the Anywhere wordmark, drawn from the design canvas logo component.</summary>
public sealed class LogoMark : D2DControl {
  private int markSize = 36;

  public LogoMark() {
    Fit();
  }

  /// <summary>Ring-mark edge in pixels; the wordmark is 0.6 of it and the gap 0.22.</summary>
  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public int MarkSize {
    get => markSize;
    set {
      markSize = value;
      Fit();
      Invalidate();
    }
  }

  private int Gap => (int)Math.Round(markSize * 0.22);

  private Font WordFont() => Typography.Ui(markSize * 0.6f, FontStyle.Bold);

  private void Fit() {
    using var font = WordFont();
    var word = D2DCanvas.Shared.Measure("Anywhere", font);
    Size = new Size(markSize + Gap + (int)Math.Ceiling(word.Width), markSize);
  }

  protected override void Render(D2DCanvas canvas, Rectangle bounds) {
    var scale = markSize / 32f;
    var stroke = 2.6f * scale;
    canvas.StrokeEllipse(new PointF(12.5f * scale, 16f * scale), 8f * scale, Colors.Accent, stroke);
    canvas.StrokeEllipse(new PointF(19.5f * scale, 16f * scale), 8f * scale, Colors.Accent, stroke);
    using var font = WordFont();
    canvas.Text("Anywhere", new RectangleF(markSize + Gap, 0, bounds.Width - markSize - Gap, bounds.Height), Colors.Text, font);
  }
}
