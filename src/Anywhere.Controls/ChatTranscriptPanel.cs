using Anywhere.Design;

namespace Anywhere.Controls;

public sealed class ChatTranscriptPanel : FlowLayoutPanel {
  private ChatBubble? currentAgentBubble;
  private string currentAgentText = string.Empty;

  public ChatTranscriptPanel() {
    FlowDirection = FlowDirection.TopDown;
    AutoScroll = true;
    WrapContents = false;
    Dock = DockStyle.Fill;
    BackColor = Colors.Background;
    Padding = new Padding(16, 12, 16, 12);
    ClientSizeChanged += (_, _) => ResizeBubbles();
  }

  /// <summary>Number of messages shown.</summary>
  public int MessageCount => Controls.Count;

  public void AppendMessage(string role, string markdown) =>
    AddBubble(RoleOf(role), markdown);

  public void StartAgentMessage() {
    currentAgentText = string.Empty;
    currentAgentBubble = AddBubble(ChatRole.Agent, string.Empty);
  }

  public void AppendToCurrentAgentMessage(string chunk) {
    if (currentAgentBubble is null) StartAgentMessage();
    currentAgentText += chunk;
    currentAgentBubble!.Markdown = currentAgentText;
    LayoutBubble(currentAgentBubble);
    ScrollControlIntoView(currentAgentBubble);
  }

  private ChatBubble AddBubble(ChatRole role, string markdown) {
    var bubble = new ChatBubble { Role = role, Markdown = markdown };
    Controls.Add(bubble);
    LayoutBubble(bubble);
    ScrollControlIntoView(bubble);
    return bubble;
  }

  private static ChatRole RoleOf(string role) => role switch {
    "user" => ChatRole.User,
    "system" => ChatRole.System,
    _ => ChatRole.Agent,
  };

  // Bubbles shrink-wrap their content up to 70% (user) or 78% (agent) of the
  // transcript width; user messages hug the right edge, everyone else the left.
  private void LayoutBubble(ChatBubble bubble) {
    var avail = Math.Max(0, ClientSize.Width - Padding.Horizontal);
    var cap = Math.Max(120, avail * (bubble.Role == ChatRole.User ? 70 : 78) / 100);

    bubble.Width = Math.Min(bubble.Measure(cap).Width, cap);
    bubble.Height = bubble.LayoutBody();

    var left = bubble.Role == ChatRole.User ? Math.Max(0, avail - bubble.Width) : 0;
    bubble.Margin = new Padding(left, 6, 0, 6);
  }

  private void ResizeBubbles() {
    foreach (Control control in Controls)
      if (control is ChatBubble bubble) LayoutBubble(bubble);
  }
}
