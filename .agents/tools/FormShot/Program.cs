// FormShot: open one Anywhere form in isolation and save a PNG of it.
//
// Usage (from the repo root; --artifacts-path keeps the build away from the running app's locks):
//   dotnet run --project .agents/tools/FormShot --artifacts-path .agents/tools/FormShot/obj/artifacts -- <FormName> <out.png> [--delay <ms>] [--click x,y]... [--tree] [--db <file>] [--keep]
//
//   <FormName>  type name in the Anywhere assembly, e.g. AgentProfileForm, AddModelForm, SplashForm, ChatForm
//   <out.png>   output path
//   --delay     milliseconds to wait after Shown before capturing (default 800)
//   --click x,y click at this form-client point before capturing (repeatable, in order)
//   --tree      also print every control's type, bounds, and colors to stdout
//   --db        use this SQLite file instead of a freshly seeded temporary one (never the user's real database unless passed)
//   --keep      keep the temporary seeded database and print its path
//
// Constructor arguments are resolved by type: ProfileRepository, SessionRepository, MessageRepository,
// AnywhereDbContext, AgentProfile (the seeded Claude Code profile), string (the current directory).
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;
using Anywhere.Models;
using Anywhere.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FormShot;

internal static class Program {
  [DllImport("user32.dll")]
  private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdcBlt, uint flags);

  [StructLayout(LayoutKind.Sequential)]
  private struct NativeRect {
    public int Left;
    public int Top;
    public int Right;
    public int Bottom;
  }

  [DllImport("user32.dll")]
  private static extern bool GetWindowRect(IntPtr hwnd, out NativeRect rect);

  [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
  private static extern int GetWindowLong(IntPtr hwnd, int index);

  [DllImport("user32.dll")]
  private static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);

  private static void Click(Form form, Point formPoint) {
    Control target = form;
    var local = formPoint;
    while (target.GetChildAtPoint(local) is { } child) {
      local = new Point(local.X - child.Left, local.Y - child.Top);
      target = child;
    }
    var lParam = (IntPtr)((local.Y << 16) | (local.X & 0xFFFF));
    SendMessage(target.Handle, 0x0201 /* WM_LBUTTONDOWN */, (IntPtr)1, lParam);
    SendMessage(target.Handle, 0x0202 /* WM_LBUTTONUP */, IntPtr.Zero, lParam);
  }

  [STAThread]
  private static int Main(string[] args) {
    if (args.Length < 2) {
      Console.Error.WriteLine("usage: FormShot <FormName> <out.png> [--delay <ms>] [--tree] [--db <file>] [--keep]");
      return 2;
    }

    var formName = args[0];
    var output = Path.GetFullPath(args[1]);
    var delay = 800;
    var tree = false;
    var keep = false;
    var edges = false;
    var deactivate = false;
    var maximize = false;
    var dblClickCaption = 0;
    var hits = new List<Point>();
    string? dbPath = null;
    var clicks = new List<Point>();
    for (var i = 2; i < args.Length; i++) {
      switch (args[i]) {
        case "--click": {
            var xy = args[++i].Split(',');
            clicks.Add(new Point(int.Parse(xy[0]), int.Parse(xy[1])));
            break;
          }
        case "--delay": delay = int.Parse(args[++i]); break;
        case "--tree": tree = true; break;
        case "--edges": edges = true; break;
        case "--deactivate": deactivate = true; break;
        case "--maximize": maximize = true; break;
        case "--dblclick-caption": dblClickCaption = int.Parse(args[++i]); break;
        case "--hit": {
            var xy = args[++i].Split(',');
            hits.Add(new Point(int.Parse(xy[0]), int.Parse(xy[1])));
            break;
          }
        case "--keep": keep = true; break;
        case "--db": dbPath = Path.GetFullPath(args[++i]); break;
      }
    }

    var seeded = dbPath is null;
    dbPath ??= Path.Combine(Path.GetTempPath(), $"formshot-{Guid.NewGuid():N}.db");
    Environment.SetEnvironmentVariable("ANYWHERE_DB", dbPath);
    if (seeded) Seed(dbPath);

    var assembly = typeof(Anywhere.Persistence.ProfileRepository).Assembly;
    var type = assembly.GetTypes().FirstOrDefault(t => t.Name == formName && typeof(Form).IsAssignableFrom(t));
    if (type is null) {
      Console.Error.WriteLine($"no Form named {formName} in {assembly.GetName().Name}");
      return 2;
    }

    ApplicationConfiguration.Initialize();
#pragma warning disable WFO5001 // Application.SetColorMode is experimental (dark mode).
    Application.SetColorMode(SystemColorMode.Dark);
#pragma warning restore WFO5001

    using var db = new AnywhereDbContext(dbPath);
    var form = Construct(type, db);
    form.StartPosition = FormStartPosition.Manual;
    form.Location = new Point(40, 40);
    form.ShowInTaskbar = false;

    var exit = 0;
    form.Shown += async (_, _) => {
      try {
        await Task.Delay(delay);
        foreach (var point in clicks) {
          Click(form, point);
          await Task.Delay(300);
        }
        if (maximize) {
          form.WindowState = FormWindowState.Maximized;
          await Task.Delay(500);
          var origin = form.PointToScreen(Point.Empty);
          Application.DoEvents();
          GetWindowRect(form.Handle, out var rect);
          Console.WriteLine($"state={form.WindowState} windowRect=({rect.Left},{rect.Top},{rect.Right},{rect.Bottom}) maximumSize={form.MaximumSize} dpi={form.DeviceDpi}");
          Console.WriteLine($"maximized bounds={form.Bounds} clientOrigin={origin} clientSize={form.ClientSize} workingArea={Screen.FromControl(form).WorkingArea}");
        }
        for (var n = 0; n < dblClickCaption; n++) {
          // WM_NCLBUTTONDBLCLK on the caption (wParam HTCAPTION): should toggle maximize.
          SendMessage(form.Handle, 0x00A3, (IntPtr)2, IntPtr.Zero);
          await Task.Delay(500);
          Console.WriteLine($"after caption double-click {n + 1}: state={form.WindowState}");
        }
        foreach (var point in hits) {
          // Offsets are from the window's top-left corner; the result is the WM_NCHITTEST code (1 client, 2 caption, 10-17 sizing edges, 18 border, 20 close).
          var screen = new Point(form.Left + point.X, form.Top + point.Y);
          var code = SendMessage(form.Handle, 0x0084, IntPtr.Zero, (IntPtr)((screen.Y << 16) | (screen.X & 0xFFFF)));
          Console.WriteLine($"hit({point.X},{point.Y}) = {code}");
        }
        if (deactivate) {
          // A focus change makes the system repaint the non-client area (WM_NCACTIVATE, wParam false = inactive).
          SendMessage(form.Handle, 0x0086, IntPtr.Zero, IntPtr.Zero);
          await Task.Delay(300);
        }
        Console.WriteLine($"style=0x{GetWindowLong(form.Handle, -16):x8}");
        Application.DoEvents();
        using var bmp = new Bitmap(form.Width, form.Height);
        using (var g = Graphics.FromImage(bmp)) {
          var hdc = g.GetHdc();
          var ok = PrintWindow(form.Handle, hdc, 0x2 /* PW_RENDERFULLCONTENT */);
          g.ReleaseHdc(hdc);
          if (!ok) {
            Console.Error.WriteLine("PrintWindow failed");
            exit = 1;
          }
        }
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        bmp.Save(output, ImageFormat.Png);
        Console.WriteLine($"{formName} {form.Width}x{form.Height} -> {output}");
        if (edges) ReportEdges(form, bmp);
        if (tree) Dump(form, 0);
      } catch (Exception ex) {
        Console.Error.WriteLine(ex);
        exit = 1;
      } finally {
        form.Close();
        Application.Exit();
      }
    };
    Application.Run(form);

    SqliteCleanup();
    if (seeded && !keep) {
      File.Delete(dbPath);
    } else if (seeded) {
      Console.WriteLine($"db: {dbPath}");
    }
    return exit;
  }

  /// <summary>Prints window and client geometry plus the pixel run of each edge in the capture, to find frame artifacts.</summary>
  private static void ReportEdges(Form form, Bitmap bmp) {
    var origin = form.PointToScreen(Point.Empty);
    Console.WriteLine($"bounds={form.Bounds} client={form.ClientSize} clientOffset=({origin.X - form.Left},{origin.Y - form.Top})");
    var mid = new Point(bmp.Width / 2, bmp.Height / 2);
    Console.WriteLine("top column x=mid: " + Run(bmp, mid.X, 0, 0, 1, 14));
    Console.WriteLine("bottom column x=mid: " + Run(bmp, mid.X, bmp.Height - 1, 0, -1, 14));
    Console.WriteLine("left row y=mid: " + Run(bmp, 0, mid.Y, 1, 0, 14));
    Console.WriteLine("right row y=mid: " + Run(bmp, bmp.Width - 1, mid.Y, -1, 0, 14));
  }

  private static string Run(Bitmap bmp, int x, int y, int dx, int dy, int count) {
    var parts = new List<string>();
    for (var i = 0; i < count; i++) {
      var c = bmp.GetPixel(x + (dx * i), y + (dy * i));
      parts.Add($"{c.R:x2}{c.G:x2}{c.B:x2}");
    }
    return string.Join(" ", parts);
  }

  private static void SqliteCleanup() => Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();

  private static Form Construct(Type type, AnywhereDbContext db) {
    const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    var ctor = type.GetConstructors(all).OrderBy(c => c.GetParameters().Length).First();
    var values = ctor.GetParameters().Select(p => Resolve(p.ParameterType, db)).ToArray();
    return (Form)ctor.Invoke(values);
  }

  private static object? Resolve(Type t, AnywhereDbContext db) {
    var underlying = Nullable.GetUnderlyingType(t) ?? t;
    if (underlying == typeof(ProfileRepository)) return new ProfileRepository(db);
    if (underlying == typeof(SessionRepository)) return new SessionRepository(db);
    if (underlying == typeof(MessageRepository)) return new MessageRepository(db);
    if (underlying == typeof(AnywhereDbContext)) return db;
    if (underlying == typeof(AgentProfile)) return db.Profiles.OrderByDescending(p => p.Id).First();
    if (underlying == typeof(string)) return Environment.CurrentDirectory;
    return underlying.IsValueType ? Activator.CreateInstance(underlying) : null;
  }

  private static void Seed(string dbPath) {
    using var db = new AnywhereDbContext(dbPath);
    db.Database.Migrate();
    db.Profiles.Add(new AgentProfile {
      Name = "Mock",
      Command = "python",
      Args = ["src/Anywhere.Tests/FakeAgent/fake_agent.py"],
    });
    db.Profiles.Add(new AgentProfile {
      Name = "Claude Code",
      Command = @"C:\Program Files\nodejs\npx.cmd",
      Args = ["-y", "@agentclientprotocol/claude-agent-acp"],
      WorkingDir = @"C:\Users\enigm\Projects",
      Models = [
        new AgentModel("Sonnet 5.5", "claude-sonnet-5-5"),
        new AgentModel("Opus 5.5", "claude-opus-5-5"),
        new AgentModel("Haiku 5.5", "claude-haiku-5-5"),
      ],
    });
    db.SaveChanges();
    var profileId = db.Profiles.OrderByDescending(p => p.Id).First().Id;
    foreach (var (dir, age) in new[] { (@"C:\Users\enigm\Projects\Applications\ai-anywhere", 0), (@"C:\Users\enigm\Projects\game", 1), (@"C:\Users\enigm\Projects\site", 7), (@"C:\Users\enigm\Projects\tools", 100) }) {
      db.Sessions.Add(new Session { ProfileId = profileId, WorkingDir = dir, CreatedAt = DateTime.UtcNow.AddDays(-age) });
    }
    db.SaveChanges();
  }

  private static void Dump(Control c, int depth) {
    Console.WriteLine($"{new string(' ', depth * 2)}{c.GetType().Name} {c.Bounds} back={c.BackColor.Name} fore={c.ForeColor.Name} font={c.Font.Name} {c.Font.Size}{(c.Font.Unit == GraphicsUnit.Pixel ? "px" : "pt")}");
    foreach (Control child in c.Controls) Dump(child, depth + 1);
  }
}
