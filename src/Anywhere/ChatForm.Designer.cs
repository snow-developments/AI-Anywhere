using Anywhere.Controls;
using Anywhere.Design;

namespace Anywhere;

partial class ChatForm {
  private System.ComponentModel.IContainer? components = null;

  private ChatTranscriptPanel transcript = null!;
  private PermissionDiffPanel permissionPanel = null!;
  private ChatInputPanel inputPanel = null!;
  private DebugLog debugLog = null!;
  private SurfacePanel restartBar = null!;
  private RoundedButton restartButton = null!;
  private SurfacePanel headerBar = null!;
  private PillButton agentPill = null!;
  private PillButton modelPill = null!;
  private PillButton folderPill = null!;
  private IconButton settingsButton = null!;
  private IconButton historyButton = null!;
  private HistoryPanel historyPanel = null!;

  protected override void Dispose(bool disposing) {
    if (disposing && (components != null))
      components.Dispose();
    base.Dispose(disposing);
  }

  #region Windows Form Designer generated code

  private void InitializeComponent() {
    components = new System.ComponentModel.Container();
    SuspendLayout();

    transcript = new ChatTranscriptPanel();
    permissionPanel = new PermissionDiffPanel();
    inputPanel = new ChatInputPanel();
    debugLog = new DebugLog { Dock = DockStyle.Bottom, Height = 160, Visible = false, BackColor = Colors.Surface, ForeColor = Colors.Text };
    restartButton = new RoundedButton { Text = "Restart Agent", Look = ButtonLook.Outline, Location = new Point(16, 8) };
    restartBar = new SurfacePanel { Dock = DockStyle.Top, Height = 48, BackColor = Colors.Background, Borders = Edges.Bottom, Visible = false };
    restartButton.Click += OnRestartAgentClicked;
    restartBar.Controls.Add(restartButton);

    // Header: agent, model and folder pills on the left; settings and history on the right.
    agentPill = new PillButton { Text = "Agent", Leading = Glyph.Terminal, Chevron = true };
    modelPill = new PillButton { Text = "Model", Chevron = true };
    folderPill = new PillButton { Text = "(no directory)", Leading = Glyph.Folder, Muted = true };
    settingsButton = new IconButton { Glyph = Glyph.Gear, ToolTipText = "Settings" };
    historyButton = new IconButton { Glyph = Glyph.History, ToolTipText = "Conversation History" };
    headerBar = new SurfacePanel { Dock = DockStyle.Top, Height = 48, BackColor = Colors.Background, Borders = Edges.Bottom };
    headerBar.Controls.Add(agentPill);
    headerBar.Controls.Add(modelPill);
    headerBar.Controls.Add(folderPill);
    headerBar.Controls.Add(settingsButton);
    headerBar.Controls.Add(historyButton);
    headerBar.Layout += (_, _) => LayoutHeader();
    agentPill.SizeChanged += (_, _) => LayoutHeader();
    modelPill.SizeChanged += (_, _) => LayoutHeader();

    historyPanel = new HistoryPanel { Dock = DockStyle.Right, Visible = false };

    inputPanel.Dock = DockStyle.Bottom;

    // Docking resolves last-added-first: the title bar (moved last on load) claims the top edge, then the
    // history column, header, restart bar, prompt, permission card, debug log, and the transcript fills the rest.
    Controls.Add(transcript);
    Controls.Add(debugLog);
    Controls.Add(permissionPanel);
    Controls.Add(inputPanel);
    Controls.Add(restartBar);
    Controls.Add(headerBar);
    Controls.Add(historyPanel);

    AutoScaleMode = AutoScaleMode.None;
    ClientSize = new Size(1100, 720);
    MinimumSize = new Size(760, 520);
    StartPosition = FormStartPosition.CenterScreen;
    Text = "Anywhere";
    ShowLogo = true;

    ResumeLayout(performLayout: false);
    PerformLayout();
  }

  #endregion
}
