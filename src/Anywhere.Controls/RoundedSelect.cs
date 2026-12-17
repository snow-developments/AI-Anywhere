using System.ComponentModel;
using Anywhere.Design;

namespace Anywhere.Controls;

/// <summary>
/// Dropdown from the design canvas: 32px, 6px radius, 13px text, chevron at the
/// right. Clicking opens a menu of the items under the control.
/// </summary>
public sealed class RoundedSelect : D2DControl {
  private readonly List<object> items = [];
  private Func<object, string> label = o => o.ToString() ?? string.Empty;
  private int selected = -1;
  private bool hover;

  public RoundedSelect() {
    SetStyle(ControlStyles.Selectable, true);
    Font = Typography.Ui(13);
    Height = 32;
    Cursor = Cursors.Hand;
    TabStop = true;
  }

  public event EventHandler? SelectedIndexChanged;

  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public int SelectedIndex {
    get => selected;
    set {
      var next = value >= 0 && value < items.Count ? value : -1;
      if (next == selected) return;
      selected = next;
      Invalidate();
      SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
    }
  }

  [Browsable(false)]
  public object? SelectedItem => selected >= 0 ? items[selected] : null;

  public void SetItems<T>(IEnumerable<T> source, Func<T, string> display) where T : notnull {
    items.Clear();
    items.AddRange(source.Cast<object>());
    label = o => display((T)o);
    selected = -1;
    SelectedIndex = items.Count > 0 ? 0 : -1;
    Invalidate();
  }

  protected override void OnMouseEnter(EventArgs e) {
    hover = true;
    Invalidate();
    base.OnMouseEnter(e);
  }

  protected override void OnMouseLeave(EventArgs e) {
    hover = false;
    Invalidate();
    base.OnMouseLeave(e);
  }

  protected override void OnMouseDown(MouseEventArgs e) {
    Focus();
    if (e.Button == MouseButtons.Left) ShowMenu();
    base.OnMouseDown(e);
  }

  protected override void OnKeyDown(KeyEventArgs e) {
    if (e.KeyCode is Keys.Space or Keys.Enter or Keys.F4) {
      ShowMenu();
    } else if (e.KeyCode == Keys.Down) {
      SelectedIndex = Math.Min(items.Count - 1, selected + 1);
    } else if (e.KeyCode == Keys.Up) {
      SelectedIndex = Math.Max(0, selected - 1);
    }
    base.OnKeyDown(e);
  }

  protected override bool IsInputKey(Keys keyData) => keyData is Keys.Up or Keys.Down || base.IsInputKey(keyData);

  private void ShowMenu() {
    if (items.Count == 0) return;
    var menu = new ContextMenuStrip { Font = Typography.Ui(13), MinimumSize = new Size(Width, 0) };
    for (var i = 0; i < items.Count; i++) {
      var index = i;
      var item = new ToolStripMenuItem(label(items[i])) { Checked = i == selected };
      item.Click += (_, _) => SelectedIndex = index;
      menu.Items.Add(item);
    }
    menu.Closed += (_, _) => menu.BeginInvoke(menu.Dispose);
    menu.Show(this, new Point(0, Height + 2));
  }

  protected override void OnGotFocus(EventArgs e) {
    Invalidate();
    base.OnGotFocus(e);
  }

  protected override void OnLostFocus(EventArgs e) {
    Invalidate();
    base.OnLostFocus(e);
  }

  protected override void Render(D2DCanvas canvas, Rectangle bounds) {
    var rect = new RectangleF(0, 0, bounds.Width, bounds.Height);
    canvas.FillRoundRect(rect, 6, hover ? Colors.Hover : Colors.Surface);
    canvas.StrokeRoundRect(rect, 6, Focused && ShowFocusCues ? Colors.Accent : Colors.Border);
    var text = selected >= 0 ? label(items[selected]) : string.Empty;
    canvas.Text(text, new RectangleF(10, 0, bounds.Width - 10 - 30, bounds.Height), Colors.Text, Font);
    // 6px-wide chevron, 1.4px round stroke, 10px from the right edge.
    var cx = bounds.Width - 10 - 5;
    var cy = bounds.Height / 2f;
    canvas.Polyline([new PointF(cx - 3.5f, cy - 1.5f), new PointF(cx, cy + 2f), new PointF(cx + 3.5f, cy - 1.5f)], Colors.Text, 1.4f);
  }
}
