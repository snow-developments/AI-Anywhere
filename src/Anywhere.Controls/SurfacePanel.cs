using System.ComponentModel;
using Anywhere.Design;

namespace Anywhere.Controls;

[Flags]
public enum Edges {
  None = 0,
  Top = 1,
  Bottom = 2,
  Left = 4,
  Right = 8,
  All = Top | Bottom | Left | Right,
}

/// <summary>A container with a flat fill and 1px border edges; with <see cref="Edges.All"/> and a radius it is a rounded card. Painted with Direct2D.</summary>
public class SurfacePanel : D2DControl {
  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public Edges Borders { get; set; } = Edges.None;

  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public int Radius { get; set; }

  public SurfacePanel() {
    BackColor = Colors.Surface;
  }

  protected override void Render(D2DCanvas canvas, Rectangle bounds) {
    var rect = new RectangleF(0, 0, bounds.Width, bounds.Height);
    if (Radius > 0 && Borders == Edges.All) {
      canvas.FillRoundRect(rect, Radius, BackColor);
      canvas.StrokeRoundRect(rect, Radius, Colors.Border);
      return;
    }
    canvas.FillRect(rect, BackColor);
    if (Borders.HasFlag(Edges.Top)) canvas.FillRect(new RectangleF(0, 0, bounds.Width, 1), Colors.Border);
    if (Borders.HasFlag(Edges.Bottom)) canvas.FillRect(new RectangleF(0, bounds.Height - 1, bounds.Width, 1), Colors.Border);
    if (Borders.HasFlag(Edges.Left)) canvas.FillRect(new RectangleF(0, 0, 1, bounds.Height), Colors.Border);
    if (Borders.HasFlag(Edges.Right)) canvas.FillRect(new RectangleF(bounds.Width - 1, 0, 1, bounds.Height), Colors.Border);
  }
}
