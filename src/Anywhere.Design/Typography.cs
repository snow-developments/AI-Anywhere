using System.Drawing;
using System.Drawing.Text;
using System.Runtime.Versioning;

namespace Anywhere.Design;

[SupportedOSPlatform("windows")]
public static class Typography {
  private static readonly string uiFamily = Resolve("Segoe UI Variable Text", "Segoe UI");

  public static Font Body() => new("Segoe UI", 9f);
  public static Font Monospace() => new("Cascadia Mono", 9f);

  /// <summary>UI text at an exact pixel size, as the design canvas specifies (13px body, 12px labels).</summary>
  public static Font Ui(float pixels, FontStyle style = FontStyle.Regular)
    => new(uiFamily, pixels, style, GraphicsUnit.Pixel);

  /// <summary>Model ids and other code-like text, 12px Consolas.</summary>
  public static Font Mono(float pixels = 12f) => new("Consolas", pixels, FontStyle.Regular, GraphicsUnit.Pixel);

  private static string Resolve(params string[] candidates) {
    using var installed = new InstalledFontCollection();
    foreach (var name in candidates) {
      if (installed.Families.Any(f => f.Name == name)) return name;
    }
    return "Segoe UI";
  }
}
