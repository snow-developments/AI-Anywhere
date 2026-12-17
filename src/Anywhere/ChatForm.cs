using Anywhere.Agents;
using Anywhere.Controls;
using Anywhere.Design;
using Anywhere.Models;
using Anywhere.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Anywhere;

public partial class ChatForm : DarkForm {
  private readonly ContextMenuStrip modelMenu = new() { Font = Typography.Ui(13) };
  private List<AgentProfile> profileList = [];
  private AgentProfile? selectedProfile;
  private AnywhereDbContext? db;
  private AgentProcess? agent;
  private MessageRepository? messages;
  private ProfileRepository? profiles;
  private SessionRepository? sessions;
  private int sessionId;
  private CancellationTokenSource? sendCts;

  private readonly AgentProfile? startingProfile;

  /// <summary>
  /// The conversation's working directory — a per-conversation runtime choice,
  /// not a profile property. Picked when the conversation starts and
  /// changeable at any point via <see cref="OnChangeDirClicked"/>.
  /// </summary>
  private string? currentWorkingDir;

  public ChatForm() : this(null, null) { }

  public ChatForm(AgentProfile? profile) : this(profile, null) { }

  public ChatForm(AgentProfile? profile, string? workingDirectory) {
    startingProfile = profile;
    currentWorkingDir = workingDirectory;
    InitializeComponent();
    permissionPanel.OutcomeChosen += OnPermissionOutcomeChosen;
    inputPanel.SendRequested += OnSendRequested;
    inputPanel.CancelRequested += OnCancelRequested;
    inputPanel.FolderRequested += () => OnChangeDirClicked(null, EventArgs.Empty);
    folderPill.Click += OnChangeDirClicked;
    agentPill.Click += (_, _) => ShowProfileMenu();
    modelPill.Click += (_, _) => modelMenu.Show(modelPill, new Point(0, modelPill.Height + 4));
    settingsButton.Click += (_, _) => ShowSettingsMenu();
    historyButton.Click += async (_, _) => await ToggleHistoryAsync();
    historyPanel.NewChatRequested += () => OpenChat(selectedProfile, null);
    historyPanel.RowActivated += OnHistoryRowActivated;
    historyPanel.ArchiveRequested += OnHistoryArchiveRequested;
    Load += OnLoad;
    FormClosed += OnFormClosed;
  }

  private async void OnLoad(object? sender, EventArgs e) {
    try {
      db = new AnywhereDbContext(AnywhereDbContext.DefaultDbPath());
      db.Database.Migrate();

      profiles = new ProfileRepository(db);
      sessions = new SessionRepository(db);
      messages = new MessageRepository(db);

      await ReloadProfilesAsync(startingProfile?.Id);
      RebuildModelMenu();

      // The working directory is always an explicit per-conversation choice.
      // The splash flow supplies one; if it didn't (e.g. ChatForm opened
      // directly), prompt now rather than guessing a cwd.
      currentWorkingDir ??= PromptForDirectory(SelectedProfile?.WorkingDir);
      if (currentWorkingDir is null) {
        transcript.AppendMessage("system", "No working directory chosen. Pick one to start the agent.");
        UpdateFolderPill();
        return;
      }

      await StartAgentAsync();
    } catch (Exception ex) {
      transcript.AppendMessage("system", $"Failed to start agent: {ex.Message}");
    }
  }

  /// <summary>
  /// Repopulate the profile picker from the DB. Seeds a local dev/fake profile
  /// the first time the table is empty so the app stays runnable before the
  /// user has configured a real agent.
  /// </summary>
  private async Task ReloadProfilesAsync(int? selectId = null) {
    if (profiles is null) return;

    var all = await profiles.ListAllAsync();
    if (all.Count == 0) {
      await profiles.InsertAsync(DevFakeProfile());
      all = await profiles.ListAllAsync();
    }

    profileList = all;
    var target = selectId is { } id
      ? all.FindIndex(p => p.Id == id)
      : -1;
    selectedProfile = target >= 0 ? all[target] : all.FirstOrDefault();
    agentPill.Text = selectedProfile?.Name ?? "No Agent";
  }

  private AgentProfile? SelectedProfile => selectedProfile;

  private void ShowProfileMenu() {
    var menu = new ContextMenuStrip { Font = Typography.Ui(13) };
    foreach (var profile in profileList) {
      var item = new ToolStripMenuItem(profile.Name) { Checked = profile.Id == selectedProfile?.Id };
      item.Click += async (_, _) => await ChooseProfileAsync(profile);
      menu.Items.Add(item);
    }
    menu.Items.Add(new ToolStripSeparator());
    menu.Items.Add(new ToolStripMenuItem("Manage Profiles…", null, OnManageProfilesClicked));
    menu.Closed += (_, _) => menu.BeginInvoke(menu.Dispose);
    menu.Show(agentPill, new Point(0, agentPill.Height + 4));
  }

  private void ShowSettingsMenu() {
    var menu = new ContextMenuStrip { Font = Typography.Ui(13) };
    menu.Items.Add(new ToolStripMenuItem("Manage Profiles…", null, OnManageProfilesClicked));
    menu.Items.Add(new ToolStripMenuItem("Debug Log") { Checked = debugLog.Visible, ShortcutKeyDisplayString = "Ctrl+D", Tag = "debug" });
    ((ToolStripMenuItem)menu.Items[1]).Click += OnToggleDebugLog;
    menu.Closed += (_, _) => menu.BeginInvoke(menu.Dispose);
    menu.Show(settingsButton, new Point(settingsButton.Width, settingsButton.Height + 4), ToolStripDropDownDirection.BelowLeft);
  }

  protected override bool ProcessCmdKey(ref System.Windows.Forms.Message msg, Keys keyData) {
    if (keyData == (Keys.Control | Keys.D)) {
      OnToggleDebugLog(null, EventArgs.Empty);
      return true;
    }
    return base.ProcessCmdKey(ref msg, keyData);
  }

  /// <summary>Lay out the header: pills flow from the left, the icon buttons pin right.</summary>
  private void LayoutHeader() {
    const int gap = 8;
    var y = (headerBar.Height - 1 - agentPill.Height) / 2;
    var x = 16;
    foreach (var pill in new[] { agentPill, modelPill, folderPill }) {
      pill.Location = new Point(x, y);
      x += pill.Width + gap;
    }
    historyButton.Location = new Point(headerBar.Width - 16 - historyButton.Width, (headerBar.Height - 1 - historyButton.Height) / 2);
    settingsButton.Location = new Point(historyButton.Left - gap - settingsButton.Width, historyButton.Top);
    var room = settingsButton.Left - gap - folderPill.Left;
    folderPill.MaxWidth = Math.Max(120, room);
  }

  private async Task ToggleHistoryAsync() {
    historyPanel.Visible = !historyPanel.Visible;
    if (historyPanel.Visible) await LoadHistoryAsync();
  }

  private async Task LoadHistoryAsync() {
    if (sessions is null) return;
    var all = await sessions.ListAllAsync();
    historyPanel.SetRows(all.Select(s => new ListRow(
      new DirectoryInfo(s.WorkingDir).Name is { Length: > 0 } name ? name : s.WorkingDir,
      DateText.RelativeDay(s.CreatedAt),
      s)));
  }

  private async void OnHistoryArchiveRequested(object? tag) {
    if (tag is not Session session || sessions is null) {
      return;
    }
    try {
      await sessions.ArchiveAsync(session.Id);
      await LoadHistoryAsync();
    } catch (Exception ex) {
      transcript.AppendMessage("system", $"Failed to archive conversation: {ex.Message}");
    }
  }

  private void OnHistoryRowActivated(object? tag) {
    if (tag is not Session session) return;
    OpenChat(profileList.FirstOrDefault(p => p.Id == session.ProfileId) ?? selectedProfile, session.WorkingDir);
  }

  private void OpenChat(AgentProfile? profile, string? workingDir) {
    var form = new ChatForm(profile, workingDir) { Owner = Owner };
    form.Show();
  }

  /// <summary>
  /// (Re)start the agent subprocess for the currently selected profile,
  /// opening a fresh session row. Safe to call repeatedly — a prior agent is
  /// disposed first.
  /// </summary>
  private async Task StartAgentAsync() {
    if (sessions is null) return;

    agent?.Dispose();
    agent = null;

    var profile = SelectedProfile;
    if (profile is null) {
      transcript.AppendMessage("system", "No agent profile configured. Use Settings ▸ Manage Profiles…");
      return;
    }

    if (currentWorkingDir is null) return;

    sessionId = await sessions.InsertAsync(profile.Id, currentWorkingDir);

    var next = new AgentProcess(profile, currentWorkingDir);
    next.OnResponseChunk += chunk =>
      transcript.BeginInvoke(() => transcript.AppendToCurrentAgentMessage(chunk));
    next.OnPermissionRequested += request =>
      permissionPanel.BeginInvoke(() => permissionPanel.ShowRequest(request));
    next.OnAgentExited += reason =>
      BeginInvoke(() => {
        transcript.AppendMessage("system", $"Agent exited ({reason}).");
        restartBar.Visible = true;
      });
    next.OnProtocolWarning += line =>
      BeginInvoke(() => debugLog.AppendLine(line));

    // Publish to `agent` only after the handshake completes — otherwise a
    // prompt sent during the await races an agent whose connection/session are
    // still null and fails with "StartAsync must complete before SendPromptAsync".
    await next.StartAsync();
    agent = next;
    restartBar.Visible = false;
    UpdateFolderPill();
    RebuildModelMenu();
  }

  /// <summary>
  /// The model menu is a function of the selected agent: the models the running
  /// agent reports, else the profile's saved list, plus a Customize item that
  /// opens Agent Profiles.
  /// </summary>
  private void RebuildModelMenu() {
    var available = agent?.AvailableModels is { Count: > 0 } live
      ? live
      : SelectedProfile?.Models ?? [];
    var currentId = agent?.CurrentModelId;

    modelMenu.Items.Clear();
    foreach (var model in available) {
      var item = new ToolStripMenuItem(model.Name) {
        Tag = model,
        Checked = model.Id == currentId,
        ToolTipText = model.Id,
      };
      item.Click += OnModelChosen;
      modelMenu.Items.Add(item);
    }
    if (available.Count > 0) modelMenu.Items.Add(new ToolStripSeparator());
    var customize = new ToolStripMenuItem("Customize…");
    customize.Click += OnManageProfilesClicked;
    modelMenu.Items.Add(customize);

    modelPill.Text = available.FirstOrDefault(m => m.Id == currentId)?.Name ?? "Model";
  }

  private async void OnModelChosen(object? sender, EventArgs e) {
    if (sender is not ToolStripMenuItem { Tag: AgentModel model }) return;
    if (agent is null) {
      transcript.AppendMessage("system", "Start the agent before choosing a model.");
      return;
    }
    try {
      await agent.SetModelAsync(model.Id);
      RebuildModelMenu();
      transcript.AppendMessage("system", $"Model set to {model.Name}.");
    } catch (Exception ex) {
      transcript.AppendMessage("system", $"Failed to set model: {ex.Message}");
    }
  }

  /// <summary>
  /// Change the conversation's working directory. ACP fixes a session's
  /// <c>cwd</c> at <c>session/new</c>, so this tears down the current agent and
  /// starts a fresh session in the new directory; the persisted transcript
  /// carries over, the agent's in-memory context does not.
  /// </summary>
  private async void OnChangeDirClicked(object? sender, EventArgs e) {
    var picked = PromptForDirectory(currentWorkingDir);
    if (picked is null || picked == currentWorkingDir) return;

    var hadSession = agent is not null;
    currentWorkingDir = picked;
    try {
      if (sessions is not null && hadSession) {
        await sessions.UpdateWorkingDirAsync(sessionId, picked);
      }
      transcript.AppendMessage("system",
        hadSession ? $"Working directory changed to {picked}." : $"Working directory set to {picked}.");
      await StartAgentAsync();
    } catch (Exception ex) {
      transcript.AppendMessage("system", $"Failed to change working directory: {ex.Message}");
    }
  }

  /// <summary>
  /// Show a folder picker seeded with <paramref name="seed"/> (falling back to
  /// the OS current directory). Returns null if the user cancels.
  /// </summary>
  private string? PromptForDirectory(string? seed) {
    using var dialog = new FolderBrowserDialog {
      Description = "Working directory for this conversation",
      UseDescriptionForTitle = true,
      SelectedPath = Directory.Exists(seed) ? seed! : Environment.CurrentDirectory,
    };
    return dialog.ShowDialog(this) == DialogResult.OK ? dialog.SelectedPath : null;
  }

  private void UpdateFolderPill() => folderPill.Text = currentWorkingDir ?? "(no directory)";

  private async void OnRestartAgentClicked(object? sender, EventArgs e) {
    restartBar.Visible = false;
    try {
      await StartAgentAsync();
    } catch (Exception ex) {
      transcript.AppendMessage("system", $"Restart failed: {ex.Message}");
      restartBar.Visible = true;
    }
  }

  private void OnToggleDebugLog(object? sender, EventArgs e) => debugLog.Visible = !debugLog.Visible;

  private async Task ChooseProfileAsync(AgentProfile profile) {
    if (profile.Id == selectedProfile?.Id) return;
    selectedProfile = profile;
    agentPill.Text = profile.Name;
    if (agent is null) return;
    try {
      transcript.AppendMessage("system", $"Switched to profile “{profile.Name}”.");
      await StartAgentAsync();
    } catch (Exception ex) {
      transcript.AppendMessage("system", $"Failed to switch profile: {ex.Message}");
    }
  }

  private async void OnManageProfilesClicked(object? sender, EventArgs e) {
    if (profiles is null) return;
    using var form = new AgentProfileForm(profiles);
    form.ShowDialog(this);
    await ReloadProfilesAsync(SelectedProfile?.Id);
    RebuildModelMenu();
  }

  private async void OnSendRequested() {
    if (agent is null || messages is null) return;

    var text = inputPanel.InputBox.Text;
    if (string.IsNullOrWhiteSpace(text)) return;
    inputPanel.InputBox.Clear();

    inputPanel.ShowSuggestions = false;
    transcript.AppendMessage("user", text);
    await messages.InsertAsync(sessionId, "user", text, null);

    transcript.StartAgentMessage();
    sendCts = new CancellationTokenSource();
    inputPanel.SetBusy(true);
    try {
      var result = await agent.SendPromptAsync(text, sendCts.Token);
      await messages.InsertAsync(sessionId, "agent", result.Content, null);
    } catch (OperationCanceledException) {
      transcript.AppendMessage("system", "Cancelled.");
    } catch (Exception ex) {
      transcript.AppendMessage("system", $"Agent error: {ex.Message}");
    } finally {
      inputPanel.SetBusy(false);
      sendCts.Dispose();
      sendCts = null;
    }
  }

  private void OnCancelRequested() => sendCts?.Cancel();

  private async void OnPermissionOutcomeChosen(string requestId, PermissionOutcome outcome) {
    if (agent is null) return;
    try {
      await agent.RespondToPermissionAsync(requestId, outcome);
    } catch (Exception ex) {
      transcript.AppendMessage("system", $"Failed to respond to permission request: {ex.Message}");
    }
  }

  private void OnFormClosed(object? sender, FormClosedEventArgs e) {
    agent?.Dispose();
    db?.Dispose();
  }

  private static AgentProfile DevFakeProfile() => new() {
    Name = "fake (dev)",
    Command = "python",
    Args = [Path.GetFullPath(Path.Combine(
      AppContext.BaseDirectory, "..", "..", "..", "..",
      "Anywhere.Tests", "FakeAgent", "fake_agent.py"))],
    // WorkingDir intentionally unset — the directory is picked per conversation.
  };
}
