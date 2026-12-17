using System.Diagnostics;
using Anywhere.Controls;
using Anywhere.Models;

namespace Anywhere;

/// <summary>
/// App-shell window shown at startup. Borderless; offers a "New conversation"
/// button and a list of recent conversations. Owns the lifetime of
/// <see cref="ChatForm"/> windows opened from it. Closing the window
/// hides it to the tray rather than exiting the app; the user exits via the
/// tray icon's Exit menu item.
/// </summary>
public partial class SplashForm : DarkForm {
  internal SplashForm() {
    InitializeComponent();
    Shown += SplashForm_Shown;
  }

  private void RecentList_ItemActivated(object? sender, EventArgs e) {
    if (recentList.SelectedTag is not int sessionId) {
      return;
    }
    OpenConversation(sessionId);
  }

  private async void RecentList_ArchiveRequested(object? tag) {
    if (tag is not int sessionId) {
      return;
    }
    try {
      using var db = new AnywhereDbContext(AnywhereDbContext.DefaultDbPath());
      await new Persistence.SessionRepository(db).ArchiveAsync(sessionId);
      await LoadRecentSessionsAsync();
    } catch (Exception ex) {
      Debug.WriteLine($"SplashForm: failed to archive session {sessionId}: {ex}");
    }
  }

  private async void SplashForm_Shown(object? sender, EventArgs e) {
    try {
      await LoadRecentSessionsAsync();
      await LoadProfilesAsync();
    } catch (Exception ex) {
      // Don't crash the splash if the DB isn't ready or anything else goes
      // wrong. Show the error in a placeholder row so it's visible during smoke testing.
      recentList.SetRows([new ListRow("Could not load conversations.")]);
      Debug.WriteLine($"SplashForm: failed to load recent chats: {ex}");
    }
  }

  private async Task LoadRecentSessionsAsync() {
    using var db = new AnywhereDbContext(AnywhereDbContext.DefaultDbPath());
    var repo = new Persistence.SessionRepository(db);
    var sessions = await repo.ListAllAsync();
    if (sessions.Count == 0) {
      recentList.SetRows([new ListRow("No recent conversations.")]);
      return;
    }
    recentList.SetRows(sessions.Select(s => new ListRow(s.WorkingDir, DateText.RelativeDay(s.CreatedAt), s.Id)));
  }

  private async Task LoadProfilesAsync() {
    using var db = new AnywhereDbContext(AnywhereDbContext.DefaultDbPath());
    var all = await new Persistence.ProfileRepository(db).ListAllAsync();
    profilePicker.SetItems(all, p => p.Name);
  }

  private async Task ManageProfilesAsync() {
    using (var db = new AnywhereDbContext(AnywhereDbContext.DefaultDbPath())) {
      using var form = new AgentProfileForm(new Persistence.ProfileRepository(db));
      form.ShowDialog(this);
    }
    await LoadProfilesAsync();
  }

  /// <summary>
  /// Opens a <see cref="ChatForm"/> for the given session, or for a
  /// brand-new session if <paramref name="sessionId"/> is null. The profile
  /// chosen in the splash picker (if any) seeds the new conversation. A new
  /// conversation always requires an explicit working-directory pick — cancel
  /// aborts and the splash stays put.
  /// </summary>
  // FIXME: `sessionId` is unused — resuming an existing session is not wired yet.
  internal void OpenConversation(int? sessionId) {
    var profile = profilePicker.SelectedItem as AgentProfile;

    string? workingDir = null;
    if (sessionId is null) {
      workingDir = PromptForDirectory(profile?.WorkingDir);
      if (workingDir is null) {
        return;
      }
    }

    var form = new ChatForm(profile, workingDir) { Owner = this };
    form.Show();
    Hide();
  }

  private string? PromptForDirectory(string? seed) {
    using var dialog = new FolderBrowserDialog {
      Description = "Working directory for this conversation",
      UseDescriptionForTitle = true,
      SelectedPath = Directory.Exists(seed) ? seed! : Environment.CurrentDirectory,
    };
    return dialog.ShowDialog(this) == DialogResult.OK ? dialog.SelectedPath : null;
  }

  protected override void OnFormClosing(FormClosingEventArgs e) {
    // Closing the splash only hides it — the app stays alive in the tray so
    // the user can bring the window back. Real shutdown goes through the
    // tray icon's Exit menu item, which calls Application.Exit().
    if (e.CloseReason == CloseReason.ApplicationExitCall) {
      base.OnFormClosing(e);
      return;
    }
    Hide();
    e.Cancel = true;
  }
}
