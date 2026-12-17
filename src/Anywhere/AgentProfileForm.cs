using Anywhere.Agents;
using Anywhere.Controls;
using Anywhere.Design;
using Anywhere.Models;
using Anywhere.Persistence;

namespace Anywhere;

/// <summary>
/// Modal add / edit / delete UI over <see cref="ProfileRepository"/>. Tracks the
/// currently-loaded profile's <c>Id</c> in <see cref="editingId"/>, which is null
/// while composing a new profile.
/// </summary>
public partial class AgentProfileForm : DarkForm {
  private static readonly TimeSpan probeTimeout = TimeSpan.FromSeconds(15);

  private readonly ProfileRepository profiles;
  private List<AgentProfile> profileRows = new();
  private int? editingId;
  private AgentProfile? loaded;
  private List<AgentModel> models = new();
  private bool testing;

  public AgentProfileForm(ProfileRepository profiles) {
    this.profiles = profiles;
    InitializeComponent();
    Load += async (_, _) => await RefreshListAsync();
  }

  private async Task RefreshListAsync(int? selectId = null) {
    profileRows = await profiles.ListAllAsync();
    profileList.SetRows(profileRows.Select(p => new ListRow(p.Name)));

    if (selectId is { } id) {
      var idx = profileRows.FindIndex(p => p.Id == id);
      if (idx >= 0) {
        profileList.SelectedIndex = idx;
        return;
      }
    }
    if (profileRows.Count > 0) {
      profileList.SelectedIndex = 0;
      return;
    }
    ClearFields();
  }

  private void OnProfileSelected(object? sender, EventArgs e) {
    if (profileList.SelectedIndex < 0 || profileList.SelectedIndex >= profileRows.Count) return;
    var p = profileRows[profileList.SelectedIndex];
    loaded = p;
    editingId = p.Id;
    nameField.Text = p.Name;
    commandField.Text = p.Command;
    argsField.Text = string.Join(", ", p.Args);
    workingDirField.Text = p.WorkingDir ?? string.Empty;
    models = [.. p.Models];
    RenderModels();
    SetStatus(null);
    deleteButton.Enabled = true;
  }

  private void OnNewClicked(object? sender, EventArgs e) => ClearFields();

  private void ClearFields() {
    editingId = null;
    loaded = null;
    profileList.SelectedIndex = -1;
    nameField.Text = string.Empty;
    commandField.Text = string.Empty;
    argsField.Text = string.Empty;
    workingDirField.Text = string.Empty;
    models = new();
    RenderModels();
    SetStatus(null);
    deleteButton.Enabled = false;
  }

  private void RenderModels() => modelList.SetRows(models.Select(m => new ListRow(m.Name, m.Id)));

  private void OnAddModelClicked(object? sender, EventArgs e) {
    using var dialog = new AddModelForm();
    if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Result is not { } model) return;
    if (models.Any(m => m.Id == model.Id)) {
      MessageBox.Show(this, $"A model with id “{model.Id}” is already listed.",
        "Duplicate Model", MessageBoxButtons.OK, MessageBoxIcon.Warning);
      return;
    }
    models.Add(model);
    RenderModels();
  }

  /// <summary>Delete key on a selected model row.</summary>
  private void OnRemoveModelRequested(object? sender, EventArgs e) {
    if (modelList.SelectedIndex < 0) return;
    models.RemoveAt(modelList.SelectedIndex);
    RenderModels();
  }

  private AgentProfile BuildProfile() {
    var workingDir = workingDirField.Text.Trim();
    return new AgentProfile {
      Name = nameField.Text.Trim(),
      Command = commandField.Text.Trim(),
      Args = AgentProfileParser.ParseArgs(argsField.Text),
      // Optional per-profile default that pre-fills the conversation directory
      // picker; the actual cwd is chosen per conversation.
      WorkingDir = workingDir.Length == 0 ? null : workingDir,
      // Env has no UI in v1, so carry the existing value through on edit.
      Env = loaded?.Env ?? new(),
      Models = [.. models],
    };
  }

  private void SetStatus(string? text, bool? ok = null) {
    statusLabel.Text = text ?? string.Empty;
    statusLabel.ForeColor = ok switch {
      true => Colors.Success,
      false => Colors.Danger,
      _ => Colors.Muted,
    };
  }

  private async void OnTestClicked(object? sender, EventArgs e) {
    if (testing) return;
    var probe = BuildProfile();
    if (probe.Command.Length == 0) {
      SetStatus("Enter a command first.", false);
      return;
    }

    testing = true;
    testButton.Enabled = false;
    SetStatus("Starting agent…");
    try {
      var result = await AgentProbe.RunAsync(probe, probeTimeout);
      if (result.Connected) {
        foreach (var m in result.Models.Where(m => models.All(x => x.Id != m.Id))) models.Add(m);
        RenderModels();
      }
      SetStatus(result.Message, result.Connected);
    } finally {
      testing = false;
      testButton.Enabled = true;
    }
  }

  private async void OnSaveClicked(object? sender, EventArgs e) {
    var profile = BuildProfile();
    if (profile.Name.Length == 0 || profile.Command.Length == 0) {
      MessageBox.Show(this, "Name and Command are required.",
        "Incomplete Profile", MessageBoxButtons.OK, MessageBoxIcon.Warning);
      return;
    }

    try {
      if (editingId is { } id) {
        profile.Id = id;
        profile.CreatedAt = loaded?.CreatedAt ?? profile.CreatedAt;
        await profiles.UpdateAsync(profile);
      } else {
        await profiles.InsertAsync(profile);
      }
      await RefreshListAsync(profile.Id);
    } catch (Exception ex) {
      MessageBox.Show(this, ex.Message, "Save Failed",
        MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
  }

  private async void OnDeleteClicked(object? sender, EventArgs e) {
    if (editingId is not { } id) return;
    try {
      await profiles.DeleteAsync(id);
      await RefreshListAsync();
    } catch (Exception ex) {
      MessageBox.Show(this, ex.Message, "Delete Failed",
        MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
  }
}
