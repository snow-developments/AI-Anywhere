namespace Anywhere;

internal static class DateText {
  /// <summary>"Today", "Yesterday", "MMM d", or "MMM d, yyyy" for a UTC timestamp, in local time.</summary>
  public static string RelativeDay(DateTime utc) {
    var local = utc.ToLocalTime().Date;
    var today = DateTime.Now.Date;
    if (local == today) return "Today";
    if (local == today.AddDays(-1)) return "Yesterday";
    return local.Year == today.Year ? local.ToString("MMM d") : local.ToString("MMM d, yyyy");
  }
}
