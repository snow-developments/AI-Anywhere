namespace Anywhere.Models;

public sealed class Session {
  public int Id { get; set; }
  public int ProfileId { get; set; }
  public required string WorkingDir { get; set; }
  public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

  /// <summary>When the user archived the conversation; null while it is listed. Messages are kept.</summary>
  public DateTime? ArchivedAt { get; set; }
}
