using System.Drawing.Drawing2D;

namespace Anywhere.Controls;

public static class Shapes {
  /// <summary>Rounded rectangle whose outline lies on pixel centers, so a 1px pen stays crisp.</summary>
  public static GraphicsPath RoundedRect(Rectangle bounds, int radius) {
    var r = new RectangleF(bounds.X + 0.5f, bounds.Y + 0.5f, bounds.Width - 1, bounds.Height - 1);
    var path = new GraphicsPath();
    if (radius <= 0) {
      path.AddRectangle(r);
      return path;
    }
    var d = radius * 2f;
    path.AddArc(r.X, r.Y, d, d, 180, 90);
    path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
    path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
    path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
    path.CloseFigure();
    return path;
  }
}
