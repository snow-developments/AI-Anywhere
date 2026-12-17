using Anywhere.Design;

namespace Anywhere.Controls;

/// <summary>
/// Docked card shown when the agent requests permission for a tool call: bold tool name, one-line
/// description, an optional diff (only when the tool call carries diff content), and the actions
/// Deny, Allow for This Session, Allow Once. Collapses when nothing is pending.
/// </summary>
public sealed class PermissionDiffPanel : D2DControl {
  private const int maxDiffHeight = 132;
  private readonly Font titleFont = Typography.Ui(13, FontStyle.Bold);
  private readonly Font descriptionFont = Typography.Ui(12);
  private readonly DiffView diff = new() { Visible = false };
  private readonly RoundedButton deny = new() { Text = "Deny", Look = ButtonLook.Danger };
  private readonly RoundedButton allowAlways = new() { Text = "Allow for This Session" };
  private readonly RoundedButton allowOnce = new() { Text = "Allow Once", Look = ButtonLook.Success };

  private string? currentRequestId;
  private string tool = string.Empty;
  private string description = string.Empty;
  private bool hasDiff;

  public event Action<string, PermissionOutcome>? OutcomeChosen;

  public PermissionDiffPanel() {
    Dock = DockStyle.Bottom;
    BackColor = Colors.Background;
    Visible = false;
    Controls.Add(diff);
    Controls.Add(deny);
    Controls.Add(allowAlways);
    Controls.Add(allowOnce);
    allowOnce.Click += (_, _) => Choose(PermissionOutcome.Allow);
    allowAlways.Click += (_, _) => Choose(PermissionOutcome.AllowAlways);
    deny.Click += (_, _) => Choose(PermissionOutcome.Deny);
  }

  private int DiffHeight => hasDiff ? Math.Min(maxDiffHeight, diff.ContentHeight + 8) : 0;

  public void ShowRequest(PermissionRequest request) {
    currentRequestId = request.RequestId;
    tool = request.ToolName;
    description = request.Description;
    hasDiff = !string.IsNullOrEmpty(request.OldContent) || !string.IsNullOrEmpty(request.NewContent);
    diff.SetDiff(request.OldContent, request.NewContent);
    diff.Visible = hasDiff;
    // 12 pad, 20 title, 18 description, optional 8 + diff, 12 gap, 32 buttons, 12 pad, 8 below the card.
    Height = 12 + 20 + 18 + (hasDiff ? 8 + DiffHeight : 0) + 12 + 32 + 12 + 8;
    Visible = true;
    PerformLayout();
    Invalidate();
  }

  protected override void OnLayout(LayoutEventArgs levent) {
    base.OnLayout(levent);
    var left = 16 + 12;
    var width = Math.Max(0, Width - 32 - 24);
    var y = 12 + 20 + 18;
    if (hasDiff) {
      diff.SetBounds(left, y + 8, width, DiffHeight);
      y += 8 + DiffHeight;
    }
    y += 12;
    var x = Width - 16 - 12;
    foreach (var button in new[] { allowOnce, allowAlways, deny }) {
      x -= button.Width;
      button.Location = new Point(x, y);
      x -= 8;
    }
  }

  private void Choose(PermissionOutcome outcome) {
    if (currentRequestId is null) return;
    OutcomeChosen?.Invoke(currentRequestId, outcome);
    currentRequestId = null;
    Visible = false;
  }

  protected override void Render(D2DCanvas canvas, Rectangle bounds) {
    var card = new RectangleF(16, 0, bounds.Width - 32, bounds.Height - 8);
    canvas.FillRoundRect(card, 8, Colors.Surface);
    canvas.StrokeRoundRect(card, 8, Colors.Border);
    canvas.Text(tool, new RectangleF(card.X + 12, 12, card.Width - 24, 20), Colors.Text, titleFont);
    canvas.Text(description, new RectangleF(card.X + 12, 32, card.Width - 24, 18), Colors.Muted, descriptionFont);
  }

  protected override void Dispose(bool disposing) {
    if (disposing) {
      titleFont.Dispose();
      descriptionFont.Dispose();
    }
    base.Dispose(disposing);
  }
}
