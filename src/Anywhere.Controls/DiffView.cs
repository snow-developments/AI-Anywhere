using Anywhere.Design;

namespace Anywhere.Controls;

/// <summary>Read-only unified diff: removed lines tinted danger with a "-", added lines tinted success with a "+", 12px Consolas.</summary>
public sealed class DiffView : D2DControl {
  private const int lineHeight = 18;
  private readonly Font mono = Typography.Mono(12);
  private readonly List<(char Mark, string Text)> lines = [];
  private int scroll;

  public DiffView() {
    BackColor = Colors.Background;
  }

  protected override Color CanvasColor => BackColor;

  /// <summary>Total height the lines need, without the vertical padding.</summary>
  public int ContentHeight => lines.Count * lineHeight;

  public void SetDiff(string? oldText, string? newText) {
    lines.Clear();
    foreach (var line in Split(oldText)) lines.Add(('-', line));
    foreach (var line in Split(newText)) lines.Add(('+', line));
    scroll = 0;
    Invalidate();
  }

  private static IEnumerable<string> Split(string? text)
    => string.IsNullOrEmpty(text) ? [] : text.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');

  protected override void OnMouseWheel(MouseEventArgs e) {
    var max = Math.Max(0, ContentHeight + 8 - Height);
    scroll = Math.Clamp(scroll - (Math.Sign(e.Delta) * lineHeight), 0, max);
    Invalidate();
    base.OnMouseWheel(e);
  }

  protected override void Render(D2DCanvas canvas, Rectangle bounds) {
    canvas.PushClip(new RectangleF(0, 0, bounds.Width, bounds.Height));
    for (var i = 0; i < lines.Count; i++) {
      var top = 4 + (i * lineHeight) - scroll;
      if (top + lineHeight < 0 || top > bounds.Height) continue;
      var (mark, text) = lines[i];
      var tint = mark == '-' ? Colors.Danger : Colors.Success;
      canvas.FillRect(new RectangleF(0, top, bounds.Width, lineHeight), Color.FromArgb(0x26, tint));
      canvas.Text(mark.ToString(), new RectangleF(10, top, 12, lineHeight), tint, mono);
      canvas.Text(text, new RectangleF(26, top, bounds.Width - 36, lineHeight), Colors.Text, mono);
    }
    canvas.PopClip();
  }

  protected override void Dispose(bool disposing) {
    if (disposing) mono.Dispose();
    base.Dispose(disposing);
  }
}
