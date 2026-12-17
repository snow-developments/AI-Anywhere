using System.ComponentModel;
using Anywhere.Design;

namespace Anywhere.Controls;

/// <summary>
/// Prompt area from the design canvas: a 12px-radius container holding the multiline prompt, a plus
/// button (menu) and the round Send/Stop button, with suggestion chips underneath while the
/// conversation is empty.
/// </summary>
public sealed class ChatInputPanel : D2DControl {
  private const int promptHeight = 96;
  private static readonly (Glyph Leading, string Text)[] suggestions = [
    (Glyph.Document, "Explain this project"),
    (Glyph.CheckSquare, "Find the next TODO"),
    (Glyph.GitBranch, "Review my last change"),
    (Glyph.Play, "Run the tests"),
  ];

  private readonly SurfacePanel prompt = new() { Radius = 12, Borders = Edges.All };
  private readonly TextBox inputBox = new() {
    Multiline = true,
    BorderStyle = BorderStyle.None,
    PlaceholderText = "Describe a task or ask a question",
    ScrollBars = ScrollBars.None,
  };
  private readonly IconButton plusButton = new() { Glyph = Glyph.Plus, ToolTipText = "Add" };
  private readonly IconButton sendButton = new() { Glyph = Glyph.ArrowUp, Round = true, ToolTipText = "Send" };
  private readonly List<PillButton> chips = [];
  private bool busy;
  private bool showSuggestions = true;

  /// <summary>Raised when the user clicks Send or presses Enter.</summary>
  public event Action? SendRequested;

  /// <summary>Raised when the user clicks Stop while a prompt is in flight.</summary>
  public event Action? CancelRequested;

  /// <summary>Raised by the plus menu's Work in a Local Folder item.</summary>
  public event Action? FolderRequested;

  public TextBox InputBox => inputBox;

  public ChatInputPanel() {
    Font = Typography.Ui(13);
    BackColor = Colors.Background;
    inputBox.Font = Font;
    inputBox.BackColor = Colors.Surface;
    inputBox.ForeColor = Colors.Text;

    prompt.BackColor = Colors.Surface;
    prompt.Controls.Add(inputBox);
    prompt.Controls.Add(plusButton);
    prompt.Controls.Add(sendButton);
    Controls.Add(prompt);

    foreach (var (leading, text) in suggestions) {
      var chip = new PillButton { Leading = leading, Text = text };
      chip.Click += (_, _) => {
        inputBox.Text = text;
        inputBox.Focus();
        inputBox.SelectionStart = inputBox.TextLength;
      };
      chips.Add(chip);
      Controls.Add(chip);
    }

    plusButton.Click += (_, _) => ShowPlusMenu();
    sendButton.Click += (_, _) => {
      (busy ? CancelRequested : SendRequested)?.Invoke();
    };
    inputBox.KeyDown += (_, e) => {
      if (e.KeyCode != Keys.Enter || e.Shift || busy) return;
      e.SuppressKeyPress = true;
      SendRequested?.Invoke();
    };
    ApplyHeight();
  }

  /// <summary>Show the suggestion chips (only while the conversation is empty).</summary>
  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public bool ShowSuggestions {
    get => showSuggestions;
    set {
      showSuggestions = value;
      foreach (var chip in chips) chip.Visible = value;
      ApplyHeight();
      PerformLayout();
    }
  }

  /// <summary>Toggle the in-flight state: disables the text box and swaps Send for Stop.</summary>
  public void SetBusy(bool value) {
    busy = value;
    inputBox.Enabled = !value;
    sendButton.Glyph = value ? Glyph.Stop : Glyph.ArrowUp;
    sendButton.ToolTipText = value ? "Stop" : "Send";
    sendButton.Invalidate();
  }

  private void ApplyHeight() => Height = 8 + promptHeight + (showSuggestions ? 8 + 30 : 0) + 16;

  private void ShowPlusMenu() {
    var menu = new ContextMenuStrip { Font = Typography.Ui(13) };
    menu.Items.Add(new ToolStripMenuItem("Add Files or Photos") { Enabled = false });
    menu.Items.Add(new ToolStripMenuItem("Slash Commands") { Enabled = false });
    var folder = new ToolStripMenuItem("Work in a Local Folder");
    folder.Click += (_, _) => FolderRequested?.Invoke();
    menu.Items.Add(folder);
    menu.Closed += (_, _) => menu.BeginInvoke(menu.Dispose);
    menu.Show(plusButton, new Point(0, -menu.GetPreferredSize(Size.Empty).Height - 4));
  }

  protected override void OnLayout(LayoutEventArgs levent) {
    base.OnLayout(levent);
    prompt.SetBounds(16, 8, Math.Max(0, Width - 32), promptHeight);
    inputBox.SetBounds(14, 12, Math.Max(0, prompt.Width - 28), 44);
    plusButton.Location = new Point(8, promptHeight - 8 - plusButton.Height);
    sendButton.Location = new Point(prompt.Width - 8 - sendButton.Width, promptHeight - 8 - sendButton.Height);
    var chipsWidth = chips.Sum(c => c.Width) + (Math.Max(0, chips.Count - 1) * 8);
    var x = Math.Max(16, (Width - chipsWidth) / 2);
    foreach (var chip in chips) {
      chip.Location = new Point(x, 8 + promptHeight + 8);
      x += chip.Width + 8;
    }
  }

  protected override void Render(D2DCanvas canvas, Rectangle bounds) {
    // Clears to the transcript color; the prompt container and chips paint themselves.
  }
}
