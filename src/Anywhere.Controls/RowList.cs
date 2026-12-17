using System.ComponentModel;
using Anywhere.Design;

namespace Anywhere.Controls;

/// <summary>One list row: primary text on the left, optional monospace secondary text on the right.</summary>
public sealed record ListRow(string Primary, string? Secondary = null, object? Tag = null);

/// <summary>
/// Owner-drawn list from the design canvas. Profiles use rounded selection and
/// no dividers; models use full-width selection, dividers and a monospace id.
/// Painted with Direct2D.
/// </summary>
public sealed class RowList : D2DControl {
  private readonly List<ListRow> rows = [];
  private readonly Font primaryFont = Typography.Ui(13);
  private readonly Font secondaryFont = Typography.Mono(12);
  private readonly Font secondaryUiFont = Typography.Ui(12);
  private readonly ToolTip archiveTip = new();
  private bool archiveHovered;
  private int selected = -1;
  private int hovered = -1;
  private int scroll;

  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public int RowHeight { get; set; } = 34;

  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public bool RoundedSelection { get; set; }

  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public bool Dividers { get; set; }

  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public int InlinePadding { get; set; } = 12;

  /// <summary>Secondary text in 12px Consolas (model ids) rather than the UI font (dates).</summary>
  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public bool SecondaryMono { get; set; } = true;

  /// <summary>Show an archive icon at the right of the hovered row.</summary>
  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public bool ShowArchive { get; set; }

  /// <summary>Raised with the row's <see cref="ListRow.Tag"/> when its archive icon is clicked.</summary>
  public event Action<object?>? ArchiveRequested;

  public event EventHandler? SelectedIndexChanged;

  public event EventHandler? DeleteRequested;

  /// <summary>Raised on double-click or Enter over the selected row.</summary>
  public event EventHandler? ItemActivated;

  /// <summary>The <see cref="ListRow.Tag"/> of the selected row, or null.</summary>
  [Browsable(false)]
  public object? SelectedTag => selected >= 0 && selected < rows.Count ? rows[selected].Tag : null;

  public RowList() {
    SetStyle(ControlStyles.Selectable, true);
    TabStop = true;
    BackColor = Colors.Surface;
  }

  protected override Color CanvasColor => BackColor;

  public int Count => rows.Count;

  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public int SelectedIndex {
    get => selected;
    set {
      var next = value >= 0 && value < rows.Count ? value : -1;
      if (next == selected) return;
      selected = next;
      Invalidate();
      SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
    }
  }

  public void SetRows(IEnumerable<ListRow> items) {
    rows.Clear();
    rows.AddRange(items);
    selected = -1;
    hovered = -1;
    scroll = 0;
    Invalidate();
    SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
  }

  protected override bool IsInputKey(Keys keyData) => keyData is Keys.Up or Keys.Down or Keys.Delete or Keys.Enter || base.IsInputKey(keyData);

  protected override void OnKeyDown(KeyEventArgs e) {
    if (e.KeyCode == Keys.Down) {
      SelectedIndex = Math.Min(rows.Count - 1, selected + 1);
    } else if (e.KeyCode == Keys.Up) {
      SelectedIndex = Math.Max(0, selected - 1);
    } else if (e.KeyCode == Keys.Delete) {
      if (ShowArchive && selected >= 0 && rows[selected].Tag is not null) {
        ArchiveRequested?.Invoke(rows[selected].Tag);
      } else {
        DeleteRequested?.Invoke(this, EventArgs.Empty);
      }
    } else if (e.KeyCode == Keys.Enter && selected >= 0) {
      ItemActivated?.Invoke(this, EventArgs.Empty);
    }
    base.OnKeyDown(e);
  }

  protected override void OnMouseDoubleClick(MouseEventArgs e) {
    if (IndexAt(e.Y) >= 0) ItemActivated?.Invoke(this, EventArgs.Empty);
    base.OnMouseDoubleClick(e);
  }

  protected override void OnMouseMove(MouseEventArgs e) {
    var index = IndexAt(e.Y);
    var overArchive = index >= 0 && ArchiveVisible(index) && ArchiveRect(index).Contains(e.Location);
    if (index != hovered || overArchive != archiveHovered) {
      hovered = index;
      archiveHovered = overArchive;
      Cursor = overArchive ? Cursors.Hand : Cursors.Default;
      if (overArchive) {
        archiveTip.Show("Archive", this, ArchiveRect(index).Left - 6, ArchiveRect(index).Bottom + 2, 2500);
      } else {
        archiveTip.Hide(this);
      }
      Invalidate();
    }
    base.OnMouseMove(e);
  }

  protected override void OnMouseLeave(EventArgs e) {
    hovered = -1;
    archiveHovered = false;
    Cursor = Cursors.Default;
    archiveTip.Hide(this);
    Invalidate();
    base.OnMouseLeave(e);
  }

  protected override void OnGotFocus(EventArgs e) {
    Invalidate();
    base.OnGotFocus(e);
  }

  protected override void OnLostFocus(EventArgs e) {
    Invalidate();
    base.OnLostFocus(e);
  }

  // The icon shows on the hovered row and, for keyboard users, on the selected row while the list has focus.
  private bool ArchiveVisible(int index) =>
    ShowArchive && rows[index].Tag is not null && (index == hovered || (Focused && index == selected));

  protected override void OnMouseDown(MouseEventArgs e) {
    Focus();
    var index = IndexAt(e.Y);
    if (index >= 0 && ShowArchive && rows[index].Tag is not null && ArchiveRect(index).Contains(e.Location)) {
      ArchiveRequested?.Invoke(rows[index].Tag);
      return;
    }
    if (index >= 0) SelectedIndex = index;
    base.OnMouseDown(e);
  }

  // 24px hit box for the archive icon, 8px from the right edge of the row.
  private Rectangle ArchiveRect(int index) =>
    new(Width - 8 - 24, (index * RowHeight) - scroll + ((RowHeight - 24) / 2), 24, 24);

  protected override void OnMouseWheel(MouseEventArgs e) {
    var max = Math.Max(0, (rows.Count * RowHeight) - Height);
    scroll = Math.Clamp(scroll - (Math.Sign(e.Delta) * RowHeight), 0, max);
    Invalidate();
    base.OnMouseWheel(e);
  }

  private int IndexAt(int y) {
    var index = (y + scroll) / RowHeight;
    return y >= 0 && index >= 0 && index < rows.Count ? index : -1;
  }

  protected override void Render(D2DCanvas canvas, Rectangle bounds) {
    for (var i = 0; i < rows.Count; i++) {
      var top = (i * RowHeight) - scroll;
      if (top + RowHeight < 0 || top > bounds.Height) continue;
      var row = new RectangleF(0, top, bounds.Width, RowHeight);
      var isSelected = i == selected;
      if (isSelected || i == hovered) {
        var fill = isSelected ? Colors.Selected : Colors.Hover;
        if (RoundedSelection) {
          canvas.FillRoundRect(RectangleF.Inflate(row, 0, -1), 6, fill);
        } else {
          canvas.FillRect(row, fill);
        }
      }
      if (Dividers) canvas.FillRect(new RectangleF(0, top + RowHeight - 1, bounds.Width, 1), Colors.Border);

      var item = rows[i];
      var inner = RectangleF.Inflate(row, -InlinePadding, 0);
      var archiveHot = ArchiveVisible(i);
      if (archiveHot) {
        var box = ArchiveRect(i);
        var iconHot = archiveHovered && i == hovered;
        if (iconHot) canvas.FillRoundRect(box, 6, Color.FromArgb(0x4d, 0x4d, 0x4d));
        Glyphs.Draw(canvas, Glyph.Archive, new PointF(box.X + 12, box.Y + 12), iconHot ? Colors.Text : Colors.Muted, 1.3f);
        inner.Width -= 32;
      }
      var secondaryWidth = 0f;
      if (!archiveHot && item.Secondary is { Length: > 0 } secondary) {
        var font = SecondaryMono ? secondaryFont : secondaryUiFont;
        secondaryWidth = canvas.Measure(secondary, font).Width;
        canvas.Text(secondary, inner, Colors.Muted, font, TextAlign.Far);
        secondaryWidth += 12;
      }
      canvas.Text(item.Primary, new RectangleF(inner.X, inner.Y, Math.Max(0, inner.Width - secondaryWidth), inner.Height), Colors.Text, primaryFont);
    }
  }

  protected override void Dispose(bool disposing) {
    if (disposing) {
      archiveTip.Dispose();
      primaryFont.Dispose();
      secondaryFont.Dispose();
      secondaryUiFont.Dispose();
    }
    base.Dispose(disposing);
  }
}
