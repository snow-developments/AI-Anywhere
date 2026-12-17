using System.Drawing;

namespace Anywhere.Design;

/// <summary>Dark palette from the Anywhere design canvas. The app is dark only.</summary>
public static class Colors {
  public static readonly Color Accent = Color.FromArgb(0xb9, 0xa1, 0xe6);
  public static readonly Color OnAccent = Color.FromArgb(0x0b, 0x0b, 0x0b);
  public static readonly Color Background = Color.FromArgb(0x20, 0x20, 0x20);
  public static readonly Color Chrome = Color.FromArgb(0x2b, 0x2b, 0x2b);
  public static readonly Color Surface = Color.FromArgb(0x2b, 0x2b, 0x2b);
  public static readonly Color Border = Color.FromArgb(0x43, 0x43, 0x43);
  public static readonly Color Text = Color.FromArgb(0xf3, 0xf3, 0xf3);
  public static readonly Color Muted = Color.FromArgb(0xa6, 0xa6, 0xa6);
  public static readonly Color Selected = Color.FromArgb(0x3d, 0x3d, 0x3d);
  public static readonly Color Hover = Color.FromArgb(0x34, 0x34, 0x34);
  public static readonly Color Success = Color.FromArgb(0x6c, 0xcb, 0x5f);
  public static readonly Color Danger = Color.FromArgb(0xff, 0x99, 0xa4);
}
