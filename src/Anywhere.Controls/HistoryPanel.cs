using Anywhere.Design;

namespace Anywhere.Controls;

/// <summary>260px collapsible conversation list from the design canvas: Conversations heading, New Chat button, rows with a title and a date.</summary>
public sealed class HistoryPanel : SurfacePanel {
  private readonly Font headingFont = Typography.Ui(13, FontStyle.Bold);
  private readonly RoundedButton newChat = new() { Text = "New Chat", Height = 28, InlinePadding = 12 };
  private readonly RowList list = new() { RowHeight = 40, RoundedSelection = true, InlinePadding = 10 };

  /// <summary>Raised by the New Chat button.</summary>
  public event Action? NewChatRequested;

  /// <summary>Raised when a row is activated; carries the row's tag.</summary>
  public event Action<object?>? RowActivated;

  /// <summary>Raised with the row's tag when its archive icon is clicked.</summary>
  public event Action<object?>? ArchiveRequested;

  public HistoryPanel() {
    Width = 260;
    BackColor = Colors.Chrome;
    Borders = Edges.Left;
    list.BackColor = Colors.Chrome;
    list.SecondaryMono = false;
    list.ShowArchive = true;
    list.ArchiveRequested += tag => ArchiveRequested?.Invoke(tag);
    Controls.Add(newChat);
    Controls.Add(list);
    newChat.Click += (_, _) => NewChatRequested?.Invoke();
    list.ItemActivated += (_, _) => RowActivated?.Invoke(list.SelectedTag);
  }

  public void SetRows(IEnumerable<ListRow> rows) => list.SetRows(rows);

  protected override void OnLayout(LayoutEventArgs levent) {
    base.OnLayout(levent);
    newChat.Location = new Point(Width - 12 - newChat.Width, 10);
    list.SetBounds(8, 48, Math.Max(0, Width - 16), Math.Max(0, Height - 56));
  }

  protected override void Render(D2DCanvas canvas, Rectangle bounds) {
    base.Render(canvas, bounds);
    canvas.Text("Conversations", new RectangleF(16, 10, bounds.Width - 130, 28), Colors.Text, headingFont);
  }

  protected override void Dispose(bool disposing) {
    if (disposing) headingFont.Dispose();
    base.Dispose(disposing);
  }
}
