using Anywhere.Controls;
using Anywhere.Models;

namespace Anywhere;

/// <summary>Prompts for one model's display name and agent-side id.</summary>
public sealed class AddModelForm : DarkForm {
  private readonly LabeledField nameField = new("Name");
  private readonly LabeledField idField = new("Model Id");
  private readonly RoundedButton addButton = new() { Text = "Add", Look = ButtonLook.Accent };
  private readonly RoundedButton cancelButton = new() { Text = "Cancel" };

  public AgentModel? Result { get; private set; }

  public AddModelForm() {
    Text = "Add Model";
    ClientSize = new Size(400, 230);
    StartPosition = FormStartPosition.CenterParent;
    MaximizeBox = false;
    MinimizeBox = false;
    ShowInTaskbar = false;

    var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 16, 20, 16) };

    var buttons = new FlowLayoutPanel {
      Dock = DockStyle.Bottom,
      Height = 32,
      FlowDirection = FlowDirection.RightToLeft,
      WrapContents = false,
    };
    addButton.Margin = new Padding(8, 0, 0, 0);
    addButton.DialogResult = DialogResult.OK;
    cancelButton.DialogResult = DialogResult.Cancel;
    buttons.Controls.Add(addButton);
    buttons.Controls.Add(cancelButton);

    var gap = new Panel { Dock = DockStyle.Top, Height = 12 };
    nameField.Dock = DockStyle.Top;
    idField.Dock = DockStyle.Top;
    // Docking resolves last-added-first: buttons claim the bottom, then name, gap and id stack from the top.
    body.Controls.Add(idField);
    body.Controls.Add(gap);
    body.Controls.Add(nameField);
    body.Controls.Add(buttons);
    Controls.Add(body);

    AcceptButton = addButton;
    CancelButton = cancelButton;

    FormClosing += (_, e) => {
      if (DialogResult != DialogResult.OK) return;
      var id = idField.Text.Trim();
      if (id.Length == 0) {
        e.Cancel = true;
        MessageBox.Show(this, "Model Id is required.", "Incomplete Model",
          MessageBoxButtons.OK, MessageBoxIcon.Warning);
        return;
      }
      var name = nameField.Text.Trim();
      Result = new AgentModel(name.Length == 0 ? id : name, id);
    };
  }
}
