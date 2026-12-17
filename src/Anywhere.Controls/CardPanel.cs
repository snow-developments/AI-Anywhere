using System.Drawing.Drawing2D;
using Anywhere.Design;

namespace Anywhere.Controls;

/// <summary>
/// Rounded 8px card with a 36px heading row (12px bold muted title, optional
/// right-aligned control) over a <see cref="Body"/> that callers fill.
/// </summary>
public class CardPanel : SurfacePanel {
  private const int headerHeight = 36;
  private readonly Font titleFont = Typography.Ui(12, FontStyle.Bold);
  private readonly string caption;
  private Control? headerRight;

  public CardPanel(string caption) {
    this.caption = caption;
    Radius = 8;
    Borders = Edges.All;
    Margin = new Padding(0);
    Body.BackColor = Colors.Surface;
    Controls.Add(Body);
  }

  /// <summary>Content area below the heading row.</summary>
  public SurfacePanel Body { get; } = new();

  /// <summary>Puts <paramref name="control"/> at the right end of the heading row, 12px from the edge.</summary>
  public void SetHeaderRight(Control control) {
    headerRight = control;
    Controls.Add(control);
    control.SizeChanged += (_, _) => PlaceHeaderRight();
    PlaceHeaderRight();
  }

  protected override void OnLayout(LayoutEventArgs levent) {
    base.OnLayout(levent);
    Body.SetBounds(1, headerHeight, Math.Max(0, Width - 2), Math.Max(0, Height - headerHeight - 1));
    PlaceHeaderRight();
  }

  protected override void OnSizeChanged(EventArgs e) {
    base.OnSizeChanged(e);
    // Clip the body's bottom corners to the card's inner radius (the top corners fall outside the view).
    using var path = Shapes.RoundedRect(new Rectangle(0, -8, Body.Width, Body.Height + 8), 7);
    Body.Region?.Dispose();
    Body.Region = new Region(path);
  }

  private void PlaceHeaderRight() {
    if (headerRight is null) return;
    headerRight.Location = new Point(Width - headerRight.Width - 12, (headerHeight - headerRight.Height) / 2);
  }

  protected override void Render(D2DCanvas canvas, Rectangle bounds) {
    base.Render(canvas, bounds);
    canvas.Text(caption, new RectangleF(12, 1, bounds.Width - 24, headerHeight - 2), Colors.Muted, titleFont);
    canvas.FillRect(new RectangleF(1, headerHeight - 1, bounds.Width - 2, 1), Colors.Border);
  }

  protected override void Dispose(bool disposing) {
    if (disposing) titleFont.Dispose();
    base.Dispose(disposing);
  }
}
