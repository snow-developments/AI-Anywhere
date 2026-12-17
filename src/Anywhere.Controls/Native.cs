using System.Runtime.InteropServices;

namespace Anywhere.Controls;

/// <summary>Source-generated Win32 imports used by the custom window frame.</summary>
internal static partial class Native {
  public const int WmGetMinMaxInfo = 0x0024;
  public const int WmNcCalcSize = 0x0083;
  public const int WmNcHitTest = 0x0084;
  public const int WmNcPaint = 0x0085;
  public const int WmNcActivate = 0x0086;
  public const int WmNcMouseMove = 0x00A0;
  public const int WmNcLButtonDown = 0x00A1;
  public const int WmNcLButtonUp = 0x00A2;
  public const int WmNcLButtonDblClk = 0x00A3;
  public const int WmNcMouseLeave = 0x02A2;

  public const int HtTransparent = -1;
  public const int HtClient = 1;
  public const int HtCaption = 2;
  public const int HtMinButton = 8;
  public const int HtMaxButton = 9;
  public const int HtLeft = 10;
  public const int HtRight = 11;
  public const int HtTop = 12;
  public const int HtTopLeft = 13;
  public const int HtTopRight = 14;
  public const int HtBottom = 15;
  public const int HtBottomLeft = 16;
  public const int HtBottomRight = 17;
  public const int HtBorder = 18;
  public const int HtClose = 20;

  public const int WsCaption = 0x00C00000;
  public const int WsThickFrame = 0x00040000;
  public const int WsSysMenu = 0x00080000;

  private const uint tmeLeave = 0x2;
  private const uint tmeNonClient = 0x10;

  private const int dwmaUseImmersiveDarkMode = 20;
  private const int dwmaWindowCornerPreference = 33;
  private const int dwmaBorderColor = 34;
  private const int dwmwcpRound = 2;

  [StructLayout(LayoutKind.Sequential)]
  private struct TrackMouseEventData {
    public int Size;
    public uint Flags;
    public nint Window;
    public uint HoverTime;
  }

  /// <summary>True when the window is maximized right now; the managed WindowState lags behind WM_NCCALCSIZE.</summary>
  public static bool IsZoomed(nint window) => isZoomed(window) != 0;

  [LibraryImport("user32.dll", EntryPoint = "IsZoomed")]
  private static partial int isZoomed(nint window);

  private const int smCxSizeFrame = 32;
  private const int smCySizeFrame = 33;
  private const int smCxPaddedBorder = 92;

  [LibraryImport("user32.dll")]
  private static partial int GetSystemMetricsForDpi(int index, uint dpi);

  /// <summary>Width and height of the sizing border the system reserves around a thick-frame window at this DPI.</summary>
  public static Size SizingBorder(int dpi) {
    var padded = GetSystemMetricsForDpi(smCxPaddedBorder, (uint)dpi);
    return new Size(GetSystemMetricsForDpi(smCxSizeFrame, (uint)dpi) + padded, GetSystemMetricsForDpi(smCySizeFrame, (uint)dpi) + padded);
  }

  /// <summary>
  /// WM_GETMINMAXINFO: lParam points at MINMAXINFO (POINT reserved, maxSize, maxPosition, minTrack, maxTrack).
  /// Sets the maximized size and position, which are relative to the monitor's top-left corner.
  /// </summary>
  public static void SetMaximizedRect(nint lParam, Rectangle workArea, Rectangle monitor) {
    Marshal.WriteInt32(lParam, 8, workArea.Width);
    Marshal.WriteInt32(lParam, 12, workArea.Height);
    Marshal.WriteInt32(lParam, 16, workArea.X - monitor.X);
    Marshal.WriteInt32(lParam, 20, workArea.Y - monitor.Y);
  }

  // WM_NCCALCSIZE with wParam true: lParam points at NCCALCSIZE_PARAMS, whose first member is the
  // proposed rectangle (RECT rgrc[3]: ints left, top, right, bottom).
  public static int ProposedTop(nint lParam) => Marshal.ReadInt32(lParam, 4);

  public static void SetProposedTop(nint lParam, int top) => Marshal.WriteInt32(lParam, 4, top);

  [LibraryImport("dwmapi.dll")]
  private static partial int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);

  [LibraryImport("user32.dll", SetLastError = true)]
  private static partial int TrackMouseEvent(ref TrackMouseEventData data);

  /// <summary>Asks for a WM_NCMOUSELEAVE when the pointer leaves the non-client area.</summary>
  public static void TrackNonClientLeave(nint window) {
    var data = new TrackMouseEventData { Size = Marshal.SizeOf<TrackMouseEventData>(), Flags = tmeLeave | tmeNonClient, Window = window };
    TrackMouseEvent(ref data);
  }

  /// <summary>Dark frame, Windows 11 rounded corners, and a frame border color (COLORREF is 0x00BBGGRR). Older systems ignore the attributes.</summary>
  public static void StyleFrame(nint window, Color border) {
    var dark = 1;
    DwmSetWindowAttribute(window, dwmaUseImmersiveDarkMode, ref dark, sizeof(int));
    var corner = dwmwcpRound;
    DwmSetWindowAttribute(window, dwmaWindowCornerPreference, ref corner, sizeof(int));
    var colorRef = border.R | (border.G << 8) | (border.B << 16);
    DwmSetWindowAttribute(window, dwmaBorderColor, ref colorRef, sizeof(int));
  }
}
