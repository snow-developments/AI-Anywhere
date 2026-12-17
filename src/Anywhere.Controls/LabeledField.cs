using System.Diagnostics.CodeAnalysis;
using Anywhere.Design;

namespace Anywhere.Controls;

/// <summary>12px muted label stacked over a 32px <see cref="RoundedTextBox"/>, 4px apart (52px tall).</summary>
public sealed class LabeledField : SurfacePanel {
  private readonly TextBlock label = new() {
    Dock = DockStyle.Top,
    Height = 16,
    ForeColor = Colors.Muted,
    Font = Typography.Ui(12),
  };

  private readonly SurfacePanel gap = new() { Dock = DockStyle.Top, Height = 4 };

  public LabeledField(string caption) {
    BackColor = Colors.Background;
    gap.BackColor = Colors.Background;
    label.Text = caption;
    Box.Dock = DockStyle.Top;
    Height = 52;
    // Docking resolves last-added-first: the label claims the top edge, then the gap, then the box.
    Controls.Add(Box);
    Controls.Add(gap);
    Controls.Add(label);
  }

  public RoundedTextBox Box { get; } = new();

  [AllowNull]
  public override string Text {
    get => Box.Text;
    set => Box.Text = value;
  }
}
