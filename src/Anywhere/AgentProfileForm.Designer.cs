using Anywhere.Controls;
using Anywhere.Design;

namespace Anywhere;

partial class AgentProfileForm {
  private readonly SurfacePanel sidebar = new();
  private readonly RowList profileList = new();
  private readonly TableLayoutPanel content = new();
  private readonly LabeledField nameField = new("Name");
  private readonly LabeledField commandField = new("Command");
  private readonly LabeledField argsField = new("Args (comma-separated)");
  private readonly LabeledField workingDirField = new("Default Directory (Optional)");
  private readonly CardPanel modelsCard = new("Models");
  private readonly RoundedButton addModelButton = new();
  private readonly RowList modelList = new();
  private readonly TableLayoutPanel footer = new();
  private readonly FlowLayoutPanel footerRight = new();
  private readonly RoundedButton testButton = new();
  private readonly Label statusLabel = new();
  private readonly RoundedButton newButton = new();
  private readonly RoundedButton deleteButton = new();
  private readonly RoundedButton saveButton = new();

  private void InitializeComponent() {
    SuspendLayout();

    Text = "Agent Profiles";
    ClientSize = new Size(720, 520);
    StartPosition = FormStartPosition.CenterParent;
    MaximizeBox = false;
    MinimizeBox = false;
    ShowInTaskbar = false;

    //
    // sidebar + profileList
    //
    sidebar.Dock = DockStyle.Left;
    sidebar.Width = 170;
    sidebar.BackColor = Colors.Chrome;
    sidebar.Borders = Edges.Right;
    sidebar.Padding = new Padding(8, 8, 9, 8);
    profileList.Dock = DockStyle.Fill;
    profileList.BackColor = Colors.Chrome;
    profileList.RowHeight = 34;
    profileList.RoundedSelection = true;
    profileList.InlinePadding = 10;
    profileList.SelectedIndexChanged += OnProfileSelected;
    sidebar.Controls.Add(profileList);

    //
    // content: four fields, models card, footer
    //
    content.Dock = DockStyle.Fill;
    content.Padding = new Padding(20, 16, 20, 16);
    content.ColumnCount = 1;
    content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
    content.RowCount = 6;
    for (var i = 0; i < 4; i++) content.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
    content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
    content.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));

    foreach (var (field, row) in new[] { (nameField, 0), (commandField, 1), (argsField, 2), (workingDirField, 3) }) {
      field.Dock = DockStyle.Fill;
      field.Margin = new Padding(0, 0, 0, 12);
      content.Controls.Add(field, 0, row);
    }

    //
    // modelsCard: rounded 8px card, header row plus divided rows
    //
    modelsCard.Dock = DockStyle.Fill;
    addModelButton.Text = "Add Model";
    addModelButton.Font = Typography.Ui(12);
    addModelButton.Height = 24;
    addModelButton.InlinePadding = 10;
    addModelButton.Click += OnAddModelClicked;
    modelsCard.SetHeaderRight(addModelButton);

    modelList.Dock = DockStyle.Fill;
    modelList.RowHeight = 34;
    modelList.Dividers = true;
    modelList.InlinePadding = 12;
    modelList.DeleteRequested += OnRemoveModelRequested;
    modelsCard.Body.Controls.Add(modelList);
    content.Controls.Add(modelsCard, 0, 4);

    //
    // footer
    //
    footer.Dock = DockStyle.Fill;
    footer.Margin = new Padding(0);
    footer.Padding = new Padding(0, 12, 0, 0);
    footer.ColumnCount = 3;
    footer.RowCount = 1;
    footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
    footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
    footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
    footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

    testButton.Text = "Test Connection";
    testButton.Click += OnTestClicked;
    statusLabel.AutoSize = false;
    statusLabel.Dock = DockStyle.Fill;
    statusLabel.Margin = new Padding(10, 0, 10, 0);
    statusLabel.Font = Typography.Ui(12);
    statusLabel.TextAlign = ContentAlignment.MiddleLeft;
    statusLabel.ForeColor = Colors.Muted;

    footerRight.Dock = DockStyle.Fill;
    footerRight.Margin = new Padding(0);
    footerRight.AutoSize = true;
    footerRight.WrapContents = false;
    footerRight.FlowDirection = FlowDirection.LeftToRight;
    newButton.Text = "New";
    newButton.Click += OnNewClicked;
    newButton.Margin = new Padding(0, 0, 8, 0);
    deleteButton.Text = "Delete";
    deleteButton.Click += OnDeleteClicked;
    deleteButton.Margin = new Padding(0, 0, 8, 0);
    deleteButton.Enabled = false;
    saveButton.Text = "Save";
    saveButton.Look = ButtonLook.Accent;
    saveButton.Click += OnSaveClicked;
    footerRight.Controls.Add(newButton);
    footerRight.Controls.Add(deleteButton);
    footerRight.Controls.Add(saveButton);

    footer.Controls.Add(testButton, 0, 0);
    footer.Controls.Add(statusLabel, 1, 0);
    footer.Controls.Add(footerRight, 2, 0);
    content.Controls.Add(footer, 0, 5);

    //
    // form body. Docking resolves last-added-first: content fills what the sidebar leaves.
    //
    Controls.Add(content);
    Controls.Add(sidebar);
    ResumeLayout(false);
  }
}
