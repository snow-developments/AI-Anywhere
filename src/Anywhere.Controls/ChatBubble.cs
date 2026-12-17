using System.ComponentModel;
using Anywhere.Design;

namespace Anywhere.Controls;

/// <summary>Which side of a conversation a <see cref="ChatBubble"/> belongs to.</summary>
public enum ChatRole { User, Agent, System }

/// <summary>
/// One chat message from the design canvas: a Markdown body on a 12px-radius bubble. User bubbles are
/// the selected-gray fill, agent bubbles the surface fill with a 1px border, system notes are bare
/// muted text. The host owns geometry: call <see cref="Measure"/> for the size under a width cap, set
/// <see cref="Control.Width"/>, then call <see cref="LayoutBody"/>.
/// </summary>
public sealed class ChatBubble : D2DControl {
  private const int radius = 12;

  private readonly MarkdownLabel body = new() { Font = Typography.Ui(13) };
  private ChatRole role = ChatRole.Agent;

  public ChatBubble() {
    Padding = new Padding(14, 9, 14, 9);
    Controls.Add(body);
    ApplyRoleColors();
  }

  // Set in code by the transcript, never the VS designer.
  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public ChatRole Role {
    get => role;
    set {
      role = value;
      ApplyRoleColors();
      Invalidate();
    }
  }

  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public string Markdown {
    get => body.Text;
    set => body.Text = value;
  }

  /// <summary>Bubble size needed to show the current text within <paramref name="maxWidth"/>.</summary>
  public Size Measure(int maxWidth) {
    var inner = Math.Max(0, maxWidth - Padding.Left - Padding.Right);
    var content = body.MeasureContent(inner);
    return new Size(
      content.Width + Padding.Left + Padding.Right,
      content.Height + Padding.Top + Padding.Bottom);
  }

  /// <summary>Position and size the body for the bubble's current width; returns the height it needs.</summary>
  public int LayoutBody() {
    var inner = Math.Max(0, Width - Padding.Left - Padding.Right);
    var content = body.MeasureContent(inner);
    body.Location = new Point(Padding.Left, Padding.Top);
    body.Size = new Size(inner, content.Height);
    return content.Height + Padding.Top + Padding.Bottom;
  }

  private Color FillColor => role switch {
    ChatRole.User => Colors.Selected,
    ChatRole.System => Parent?.BackColor ?? Colors.Background,
    _ => Colors.Surface,
  };

  private void ApplyRoleColors() {
    // The Direct2D body clears to its own BackColor, so match it to the bubble
    // fill; otherwise a rectangular seam shows through the rounded corners.
    body.BackColor = FillColor;
    body.ForeColor = role == ChatRole.System ? Colors.Muted : Colors.Text;
  }

  protected override void OnParentChanged(EventArgs e) {
    base.OnParentChanged(e);
    ApplyRoleColors();
  }

  protected override void Render(D2DCanvas canvas, Rectangle bounds) {
    if (role == ChatRole.System) return;
    var rect = new RectangleF(0, 0, bounds.Width, bounds.Height);
    canvas.FillRoundRect(rect, radius, FillColor);
    if (role == ChatRole.Agent) canvas.StrokeRoundRect(rect, radius, Colors.Border);
  }
}
