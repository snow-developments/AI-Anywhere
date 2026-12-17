using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using Anywhere.Design;

namespace Anywhere.Controls;

public enum CaptionPart {
  None,
  Caption,
  Minimize,
  Maximize,
  Close,
}

/// <summary>
/// Caption strip from the design canvas: 32px tall, 12px muted title, 46px caption buttons, painted with
/// Direct2D. It owns no mouse input: it answers WM_NCHITTEST with HTTRANSPARENT so the owning
/// <see cref="DarkForm"/> sees the pointer as non-client area (drag, snap layouts, caption buttons).
/// </summary>
public sealed class TitleBar : D2DControl {
  public const int ButtonWidth = 46;
  private CaptionPart hot;
  private CaptionPart down;

  public TitleBar() {
    Dock = DockStyle.Top;
    Height = 32;
    BackColor = Colors.Chrome;
    Font = Typography.Ui(12);
  }

  [AllowNull]
  public override string Text {
    get => base.Text;
    set {
      base.Text = value;
      Invalidate();
    }
  }

  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public bool ShowLogo { get; set; }

  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public bool CanMinimize { get; set; } = true;

  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public bool CanMaximize { get; set; } = true;

  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public bool Maximized { get; set; }

  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public CaptionPart Hot {
    get => hot;
    set {
      if (hot == value) return;
      hot = value;
      Invalidate();
    }
  }

  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public CaptionPart Down {
    get => down;
    set {
      if (down == value) return;
      down = value;
      Invalidate();
    }
  }

  protected override Color CanvasColor => Colors.Chrome;

  private Rectangle Slot(CaptionPart part) {
    var index = part switch {
      CaptionPart.Close => 1,
      CaptionPart.Maximize => 2,
      CaptionPart.Minimize => CanMaximize ? 3 : 2,
      _ => 0,
    };
    return new Rectangle(Width - (ButtonWidth * index), 0, ButtonWidth, Height - 1);
  }

  private IEnumerable<CaptionPart> Buttons() {
    if (CanMinimize) yield return CaptionPart.Minimize;
    if (CanMaximize) yield return CaptionPart.Maximize;
    yield return CaptionPart.Close;
  }

  /// <summary>Which caption button (or the draggable caption) lies under <paramref name="point"/>, in this control's coordinates.</summary>
  public CaptionPart HitTest(Point point) {
    if (point.Y < 0 || point.Y >= Height) return CaptionPart.None;
    foreach (var part in Buttons()) {
      if (Slot(part).Contains(point)) return part;
    }
    return CaptionPart.Caption;
  }

  protected override void WndProc(ref Message m) {
    if (m.Msg == Native.WmNcHitTest) {
      m.Result = Native.HtTransparent;
      return;
    }
    base.WndProc(ref m);
  }

  protected override void Render(D2DCanvas canvas, Rectangle bounds) {
    canvas.FillRect(new RectangleF(0, bounds.Height - 1, bounds.Width, 1), Colors.Border);
    var buttonsWidth = ButtonWidth * Buttons().Count();
    var textLeft = 12f;
    if (ShowLogo) {
      // The 20px ring mark from the design canvas logo component.
      const float scale = 20 / 32f;
      var top = ((bounds.Height - 1) - 20) / 2f;
      canvas.StrokeEllipse(new PointF(12 + (12.5f * scale), top + (16 * scale)), 8 * scale, Colors.Accent, 2.6f * scale);
      canvas.StrokeEllipse(new PointF(12 + (19.5f * scale), top + (16 * scale)), 8 * scale, Colors.Accent, 2.6f * scale);
      textLeft = 40;
    }
    canvas.Text(Text, new RectangleF(textLeft, 0, Math.Max(0, bounds.Width - textLeft - buttonsWidth), bounds.Height - 1), Colors.Muted, Font);

    foreach (var part in Buttons()) {
      var slot = Slot(part);
      var isHot = hot == part;
      var closing = part == CaptionPart.Close;
      if (isHot) {
        var fill = closing ? Color.FromArgb(0xc4, 0x2b, 0x1c) : (down == part ? Colors.Selected : Colors.Hover);
        canvas.FillRect(slot, fill);
      }
      var ink = closing && isHot ? Color.White : Colors.Text;
      var cx = slot.X + (slot.Width / 2f);
      var cy = slot.Y + (slot.Height / 2f);
      switch (part) {
        case CaptionPart.Minimize:
          canvas.Line(new PointF(cx - 5, MathF.Floor(cy) + 0.5f), new PointF(cx + 5, MathF.Floor(cy) + 0.5f), ink);
          break;
        case CaptionPart.Maximize when Maximized:
          canvas.StrokeRoundRect(new RectangleF(cx - 5, cy - 3, 8, 8), 0, ink);
          canvas.Polyline([new PointF(cx - 2.5f, cy - 3.5f), new PointF(cx - 2.5f, cy - 5.5f), new PointF(cx + 4.5f, cy - 5.5f), new PointF(cx + 4.5f, cy + 1.5f), new PointF(cx + 2.5f, cy + 1.5f)], ink);
          break;
        case CaptionPart.Maximize:
          canvas.StrokeRoundRect(new RectangleF(cx - 5, cy - 5, 10, 10), 0, ink);
          break;
        case CaptionPart.Close:
          canvas.Line(new PointF(cx - 5, cy - 5), new PointF(cx + 5, cy + 5), ink);
          canvas.Line(new PointF(cx + 5, cy - 5), new PointF(cx - 5, cy + 5), ink);
          break;
      }
    }
  }
}
