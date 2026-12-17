using Microsoft.EntityFrameworkCore;

namespace Anywhere;

internal static class Program {
  /// <summary>
  ///  The main entry point for the application.
  /// </summary>
  [STAThread]
  internal static void Main() {
    AppDomain.CurrentDomain.UnhandledException += (_, e) => HandleException(e.ExceptionObject as Exception);
    Application.ThreadException += (_, e) => HandleException(e.Exception);
    Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

    // To customize application configuration such as set high DPI settings or default font,
    // see https://aka.ms/applicationconfiguration.
    ApplicationConfiguration.Initialize();
    // The design canvas is dark only; native menus and scrollbars follow.
#pragma warning disable WFO5001 // Application.SetColorMode is experimental (dark mode).
    Application.SetColorMode(SystemColorMode.Dark);
#pragma warning restore WFO5001

    // The splash reads profiles before any ChatForm opens, so the schema must be current first.
    using (var db = new Anywhere.Models.AnywhereDbContext(Anywhere.Models.AnywhereDbContext.DefaultDbPath())) {
      db.Database.Migrate();
    }

    var splash = new SplashForm();
    var tray = new TrayIcon(splash);
    // Ensure the tray icon is removed from the shell even on paths that skip
    // normal disposal (unhandled-exception Abort -> Environment.Exit, or a
    // host shutdown that bypasses `using`). ProcessExit fires before the
    // process tears down; destroying the icon there guarantees the shell
    // sees the hide message before we go.
    AppDomain.CurrentDomain.ProcessExit += (_, _) => tray.Destroy();
    using (tray) {
      Application.Run(splash);
    }
    tray.Destroy();
  }

  private static void HandleException(Exception? e) {
    if (e is null) return;

    var result = MessageBox.Show(
      $"An unhandled exception occurred:\n\n{(e.InnerException != null ? $"{e.Message}\n\n{e.InnerException.Message}" : e.Message)}",
      "AI Anywhere Error",
      MessageBoxButtons.AbortRetryIgnore,
      MessageBoxIcon.Error);

    if (result == DialogResult.Abort) {
      Environment.Exit(1);
    } else if (result == DialogResult.Retry) {
      Application.Restart();
    }
  }
}
