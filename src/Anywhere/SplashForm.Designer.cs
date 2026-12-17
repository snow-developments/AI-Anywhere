using Anywhere.Controls;
using Anywhere.Design;

namespace Anywhere;

partial class SplashForm {
  private readonly Panel content = new();
  private readonly LogoMark logo = new() { MarkSize = 36 };
  private readonly RoundedButton newConversationButton = new();
  private readonly RoundedSelect profilePicker = new();
  private readonly RoundedButton manageProfilesButton = new();
  private readonly CardPanel recentCard = new("Recent Conversations");
  private readonly RowList recentList = new();

  private void InitializeComponent() {
    SuspendLayout();

    Text = "Conversations";
    ClientSize = new Size(520, 384);
    MinimumSize = new Size(520, 384);
    StartPosition = FormStartPosition.CenterScreen;
    MaximizeBox = false;
    MinimizeBox = false;

    content.Dock = DockStyle.Fill;

    logo.Location = new Point(24, 20);

    newConversationButton.Text = "+ New Conversation";
    newConversationButton.Font = Typography.Ui(14);
    newConversationButton.Look = ButtonLook.Accent;
    newConversationButton.AutoSize = false;
    newConversationButton.Size = new Size(200, 36);
    newConversationButton.Location = new Point(24, 70);
    newConversationButton.Click += (_, _) => OpenConversation(null);

    profilePicker.Location = new Point(234, 72);
    profilePicker.Size = new Size(260, 32);

    manageProfilesButton.Text = "Manage Profiles…";
    manageProfilesButton.Font = Typography.Ui(12);
    manageProfilesButton.Look = ButtonLook.Link;
    manageProfilesButton.Height = 24;
    manageProfilesButton.Location = new Point(24, 120);
    manageProfilesButton.Click += async (_, _) => await ManageProfilesAsync();

    recentCard.Location = new Point(24, 156);
    recentList.Dock = DockStyle.Fill;
    recentList.RowHeight = 36;
    recentList.Dividers = true;
    recentList.InlinePadding = 12;
    recentList.ShowArchive = true;
    recentList.ItemActivated += RecentList_ItemActivated;
    recentList.ArchiveRequested += RecentList_ArchiveRequested;
    recentCard.Body.Controls.Add(recentList);

    content.Controls.Add(logo);
    content.Controls.Add(newConversationButton);
    content.Controls.Add(profilePicker);
    content.Controls.Add(manageProfilesButton);
    content.Controls.Add(recentCard);
    Controls.Add(content);

    // The picker and the card follow the content panel's docked size.
    content.SizeChanged += (_, _) => {
      profilePicker.Width = content.Width - 234 - 24;
      recentCard.Size = new Size(content.Width - 48, content.Height - 156 - 20);
    };

    ResumeLayout(performLayout: false);
    PerformLayout();
  }
}
