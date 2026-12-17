using System.Numerics;
using SharpGen.Runtime;
using Vortice;
using Vortice.DCommon;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.DXGI;
using Vortice.Mathematics;
using SdColor = System.Drawing.Color;
using SdFont = System.Drawing.Font;

namespace Anywhere.Controls;

public enum TextAlign {
  Near,
  Center,
  Far,
}

/// <summary>
/// Shared Direct2D/DirectWrite painter for every custom control. It renders through a GDI-compatible
/// DC render target bound to the control's paint DC, so child windows stay clipped out and WinForms
/// double buffering keeps working. All coordinates are pixels (the target runs at 96 DPI).
/// </summary>
public sealed class D2DCanvas : IDisposable {
  private const uint recreateTarget = 0x8899000C;

  private readonly ID2D1Factory factory = D2D1.D2D1CreateFactory<ID2D1Factory>(Vortice.Direct2D1.FactoryType.SingleThreaded);
  private readonly IDWriteFactory dwrite = DWrite.DWriteCreateFactory<IDWriteFactory>();
  private readonly Dictionary<int, ID2D1SolidColorBrush> brushes = [];
  private readonly Dictionary<(string, float, bool, bool), IDWriteTextFormat> formats = [];
  private ID2D1DCRenderTarget target;
  private ID2D1StrokeStyle roundStroke;

  public static D2DCanvas Shared { get; } = new();

  private D2DCanvas() {
    target = CreateTarget();
    roundStroke = CreateRoundStroke();
  }

  private ID2D1DCRenderTarget CreateTarget() => factory.CreateDCRenderTarget(new RenderTargetProperties(
    RenderTargetType.Default,
    new Vortice.DCommon.PixelFormat(Vortice.DXGI.Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Ignore),
    96, 96, RenderTargetUsage.GdiCompatible, FeatureLevel.Default));

  private ID2D1StrokeStyle CreateRoundStroke() => factory.CreateStrokeStyle(new StrokeStyleProperties {
    StartCap = CapStyle.Round,
    EndCap = CapStyle.Round,
    LineJoin = LineJoin.Round,
  });

  /// <summary>Binds <paramref name="g"/>'s DC, clears to <paramref name="background"/>, runs <paramref name="draw"/>, presents.</summary>
  public void Paint(Graphics g, Rectangle bounds, SdColor background, Action<D2DCanvas> draw) {
    var hdc = g.GetHdc();
    try {
      target.BindDC(hdc, new RectI(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom));
      target.BeginDraw();
      target.TextAntialiasMode = Vortice.Direct2D1.TextAntialiasMode.Cleartype;
      target.Clear(ToColor4(background));
      try {
        draw(this);
      } finally {
        try {
          target.EndDraw();
        } catch (SharpGenException ex) when ((uint)ex.ResultCode.Code == recreateTarget) {
          Recreate();
        }
      }
    } finally {
      g.ReleaseHdc(hdc);
    }
  }

  private void Recreate() {
    foreach (var brush in brushes.Values) brush.Dispose();
    brushes.Clear();
    roundStroke.Dispose();
    target.Dispose();
    target = CreateTarget();
    roundStroke = CreateRoundStroke();
  }

  private static Color4 ToColor4(SdColor c) => new(c.R / 255f, c.G / 255f, c.B / 255f, c.A / 255f);

  private ID2D1SolidColorBrush Brush(SdColor color) {
    var key = color.ToArgb();
    if (!brushes.TryGetValue(key, out var brush)) {
      brush = target.CreateSolidColorBrush(ToColor4(color));
      brushes[key] = brush;
    }
    return brush;
  }

  private static RawRectF Raw(RectangleF r) => new(r.Left, r.Top, r.Right, r.Bottom);

  private static RoundedRectangle Rounded(RectangleF r, float radius) => new(Raw(r), radius, radius);

  public void FillRect(RectangleF rect, SdColor color) => target.FillRectangle(Raw(rect), Brush(color));

  public void FillRoundRect(RectangleF rect, float radius, SdColor color) {
    if (radius <= 0) {
      FillRect(rect, color);
    } else {
      target.FillRoundedRectangle(Rounded(rect, radius), Brush(color));
    }
  }

  /// <summary>Strokes the outline just inside <paramref name="rect"/>, so a 1px border stays on whole pixels.</summary>
  public void StrokeRoundRect(RectangleF rect, float radius, SdColor color, float width = 1f) {
    var inset = RectangleF.Inflate(rect, -width / 2f, -width / 2f);
    var r = Math.Max(0, radius - (width / 2f));
    target.DrawRoundedRectangle(Rounded(inset, r), Brush(color), width);
  }

  public void Line(PointF from, PointF to, SdColor color, float width = 1f, bool round = false)
    => target.DrawLine(new Vector2(from.X, from.Y), new Vector2(to.X, to.Y), Brush(color), width, round ? roundStroke : null);

  public void Polyline(ReadOnlySpan<PointF> points, SdColor color, float width = 1f) {
    for (var i = 1; i < points.Length; i++) Line(points[i - 1], points[i], color, width, round: true);
  }

  public void StrokeEllipse(PointF center, float radius, SdColor color, float width = 1f)
    => target.DrawEllipse(new Ellipse(new Vector2(center.X, center.Y), radius, radius), Brush(color), width);

  private static float Pixels(SdFont font) => font.Unit == GraphicsUnit.Pixel ? font.Size : font.SizeInPoints * 96f / 72f;

  private IDWriteTextFormat TextFormat(SdFont font) {
    var key = (font.Name, Pixels(font), font.Bold, font.Italic);
    if (!formats.TryGetValue(key, out var format)) {
      format = dwrite.CreateTextFormat(font.Name,
        font.Bold ? FontWeight.Bold : FontWeight.Normal,
        font.Italic ? Vortice.DirectWrite.FontStyle.Italic : Vortice.DirectWrite.FontStyle.Normal,
        FontStretch.Normal,
        key.Item2);
      formats[key] = format;
    }
    return format;
  }

  /// <summary>Single-line text inside <paramref name="rect"/>, vertically centered, ellipsized when too long.</summary>
  public void Text(string text, RectangleF rect, SdColor color, SdFont font, TextAlign align = TextAlign.Near) {
    if (string.IsNullOrEmpty(text) || rect.Width <= 0 || rect.Height <= 0) return;
    using var layout = dwrite.CreateTextLayout(text, TextFormat(font), rect.Width, rect.Height);
    layout.TextAlignment = align switch {
      TextAlign.Center => Vortice.DirectWrite.TextAlignment.Center,
      TextAlign.Far => Vortice.DirectWrite.TextAlignment.Trailing,
      _ => Vortice.DirectWrite.TextAlignment.Leading,
    };
    layout.ParagraphAlignment = ParagraphAlignment.Center;
    layout.WordWrapping = WordWrapping.NoWrap;
    using var ellipsis = dwrite.CreateEllipsisTrimmingSign(layout);
    layout.SetTrimming(new Trimming { Granularity = TrimmingGranularity.Character }, ellipsis);
    if (font.Underline) layout.SetUnderline(true, new TextRange(0, (uint)text.Length));
    target.DrawTextLayout(new Vector2(rect.X, rect.Y), layout, Brush(color));
  }

  /// <summary>Size of <paramref name="text"/> on one line in <paramref name="font"/>.</summary>
  public SizeF Measure(string text, SdFont font) {
    if (string.IsNullOrEmpty(text)) return SizeF.Empty;
    using var layout = dwrite.CreateTextLayout(text, TextFormat(font), 10000f, 10000f);
    var m = layout.Metrics;
    return new SizeF(m.Width, m.Height);
  }

  public void PushClip(RectangleF rect) => target.PushAxisAlignedClip(Raw(rect), Vortice.Direct2D1.AntialiasMode.PerPrimitive);

  public void PopClip() => target.PopAxisAlignedClip();

  public void Dispose() {
    foreach (var brush in brushes.Values) brush.Dispose();
    foreach (var format in formats.Values) format.Dispose();
    roundStroke.Dispose();
    target.Dispose();
    dwrite.Dispose();
    factory.Dispose();
  }
}
