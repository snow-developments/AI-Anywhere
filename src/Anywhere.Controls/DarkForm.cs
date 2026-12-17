using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using Anywhere.Design;

namespace Anywhere.Controls;

/// <summary>
/// Dark window with a custom caption. The standard caption is removed (no WS_CAPTION) while the
/// thick frame stays, so the system still resizes, snaps and shadows it. The caption is the child
/// <see cref="TitleBar"/>; this form answers WM_NCHITTEST for it (HTCAPTION, HTCLOSE, HTMAXBUTTON,
/// HTMINBUTTON), which keeps window dragging, double-click maximize, the system menu and Windows 11
/// snap layouts native, and drives the caption button hover and press states from the non-client
/// mouse messages.
/// </summary>
public class DarkForm : Form {
  private readonly TitleBar titleBar = new();
  private bool trackingLeave;

  public DarkForm() {
    FormBorderStyle = FormBorderStyle.Sizable;
    BackColor = Colors.Background;
    ForeColor = Colors.Text;
    Font = Typography.Ui(13);
    Controls.Add(titleBar);
  }

  /// <summary>Show the ring mark at the left of the caption.</summary>
  [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
  public bool ShowLogo {
    get => titleBar.ShowLogo;
    set {
      titleBar.ShowLogo = value;
      titleBar.Invalidate();
    }
  }

  [AllowNull]
  public override string Text {
    get => base.Text;
    set {
      base.Text = value;
      titleBar.Text = value;
    }
  }

  protected override CreateParams CreateParams {
    get {
      var cp = base.CreateParams;
      cp.Style &= ~Native.WsCaption;
      cp.Style |= Native.WsThickFrame | Native.WsSysMenu;
      return cp;
    }
  }

  protected override void OnHandleCreated(EventArgs e) {
    base.OnHandleCreated(e);
    Native.StyleFrame(Handle, Colors.Border);
  }

  protected override void OnLoad(EventArgs e) {
    // Docking resolves last-added-first: put the title bar last so it claims the top edge before the body fills the rest.
    Controls.SetChildIndex(titleBar, Controls.Count - 1);
    titleBar.CanMinimize = MinimizeBox;
    titleBar.CanMaximize = MaximizeBox;
    base.OnLoad(e);
  }

  protected override void OnResize(EventArgs e) {
    base.OnResize(e);
    titleBar.Maximized = WindowState == FormWindowState.Maximized;
    titleBar.Invalidate();
  }

  private CaptionPart PartFor(int hit) => hit switch {
    Native.HtCaption => CaptionPart.Caption,
    Native.HtMinButton => CaptionPart.Minimize,
    Native.HtMaxButton => CaptionPart.Maximize,
    Native.HtClose => CaptionPart.Close,
    _ => CaptionPart.None,
  };

  protected override void WndProc(ref Message m) {
    switch (m.Msg) {
      case Native.WmNcCalcSize when m.WParam != 0:
        // Maximized: the window is already sized to the work area (WM_GETMINMAXINFO), so the client is all of it.
        // Otherwise let the system inset the left, right and bottom sizing frame (resize, snap and shadow stay
        // native), then give the caption area back to the client so the title bar can draw there.
        if (!Native.IsZoomed(Handle)) {
          var proposedTop = Native.ProposedTop(m.LParam);
          DefWndProc(ref m);
          Native.SetProposedTop(m.LParam, proposedTop);
        }
        m.Result = 0;
        return;
      case Native.WmGetMinMaxInfo:
        // Without a caption the system maximizes over the taskbar, so size to the monitor's work area.
        base.WndProc(ref m);
        var screen = Screen.FromHandle(Handle);
        Native.SetMaximizedRect(m.LParam, screen.WorkingArea, screen.Bounds);
        return;
      case Native.WmNcPaint:
        // Nothing to paint: the title bar is a client-area control.
        m.Result = 0;
        return;
      case Native.WmNcActivate:
        // lParam -1 makes the default handler update the active state without repainting the frame,
        // which would otherwise draw the classic system caption over the client on focus changes.
        m.LParam = -1;
        DefWndProc(ref m);
        titleBar.Invalidate();
        return;
      case Native.WmNcHitTest:
        base.WndProc(ref m);
        m.Result = HitTest((int)m.Result, m.LParam);
        return;
      case Native.WmNcLButtonDblClk when PartFor((int)m.WParam) == CaptionPart.Caption && MaximizeBox:
        WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
        m.Result = 0;
        return;
      case Native.WmNcMouseMove:
        titleBar.Hot = PartFor((int)m.WParam);
        if (!trackingLeave) {
          trackingLeave = true;
          Native.TrackNonClientLeave(Handle);
        }
        break;
      case Native.WmNcMouseLeave:
        trackingLeave = false;
        titleBar.Hot = CaptionPart.None;
        titleBar.Down = CaptionPart.None;
        break;
      case Native.WmNcLButtonDown or Native.WmNcLButtonDblClk when IsButton(PartFor((int)m.WParam)):
        titleBar.Down = PartFor((int)m.WParam);
        m.Result = 0;
        return;
      case Native.WmNcLButtonUp when IsButton(PartFor((int)m.WParam)):
        var pressed = titleBar.Down;
        titleBar.Down = CaptionPart.None;
        if (pressed == PartFor((int)m.WParam)) Press(pressed);
        m.Result = 0;
        return;
    }
    base.WndProc(ref m);
  }

  private static bool IsButton(CaptionPart part) => part is CaptionPart.Minimize or CaptionPart.Maximize or CaptionPart.Close;

  private void Press(CaptionPart part) {
    switch (part) {
      case CaptionPart.Minimize:
        WindowState = FormWindowState.Minimized;
        break;
      case CaptionPart.Maximize:
        WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
        break;
      case CaptionPart.Close:
        Close();
        break;
    }
  }

  private int HitTest(int systemResult, nint lParam) {
    var raw = lParam.ToInt64();
    var screen = new Point((short)(raw & 0xFFFF), (short)((raw >> 16) & 0xFFFF));

    // Fixed-size windows keep the thick frame for the shadow but never resize.
    var resizable = MaximizeBox && WindowState == FormWindowState.Normal;
    if (systemResult is >= Native.HtLeft and <= Native.HtBottomRight && !resizable) return Native.HtBorder;
    if (systemResult != Native.HtClient) {
      // The system frame has no top edge any more (the client starts at the window top), so the side hits
      // become corners within the top grip.
      var inTopGrip = resizable && screen.Y < Top + TopGrip;
      return systemResult switch {
        Native.HtLeft when inTopGrip => Native.HtTopLeft,
        Native.HtRight when inTopGrip => Native.HtTopRight,
        _ => systemResult,
      };
    }

    if (resizable && screen.Y < Top + TopGrip) return Native.HtTop;

    var local = titleBar.PointToClient(screen);
    return titleBar.HitTest(local) switch {
      CaptionPart.Minimize => Native.HtMinButton,
      CaptionPart.Maximize => Native.HtMaxButton,
      CaptionPart.Close => Native.HtClose,
      CaptionPart.Caption => Native.HtCaption,
      _ => systemResult,
    };
  }

  private int TopGrip => 5 * DeviceDpi / 96;
}
