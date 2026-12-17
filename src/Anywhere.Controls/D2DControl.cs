using Anywhere.Design;

namespace Anywhere.Controls;

/// <summary>Base for every custom-painted control: all drawing goes through <see cref="D2DCanvas"/> (Direct2D + DirectWrite).</summary>
public abstract class D2DControl : Control {
  protected D2DControl() {
    SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
  }

  /// <summary>Color the canvas is cleared to before <see cref="Render"/> runs (the parent's, so rounded corners blend in).</summary>
  protected virtual Color CanvasColor => Parent?.BackColor ?? Colors.Background;

  protected abstract void Render(D2DCanvas canvas, Rectangle bounds);

  protected override void OnPaint(PaintEventArgs e) {
    var bounds = ClientRectangle;
    if (bounds.Width <= 0 || bounds.Height <= 0) return;
    D2DCanvas.Shared.Paint(e.Graphics, bounds, CanvasColor, canvas => Render(canvas, bounds));
  }

  protected override void OnPaintBackground(PaintEventArgs e) {
    // Render clears the whole canvas itself.
  }
}
