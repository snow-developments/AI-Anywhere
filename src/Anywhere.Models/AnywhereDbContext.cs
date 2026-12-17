using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Anywhere.Models;

public sealed class AnywhereDbContext : DbContext {
  private readonly string dbPath;

  public AnywhereDbContext(string dbPath) => this.dbPath = dbPath;

  public DbSet<AgentProfile> Profiles => Set<AgentProfile>();
  public DbSet<Session> Sessions => Set<Session>();
  public DbSet<Message> Messages => Set<Message>();

  /// <summary>Database location; the <c>ANYWHERE_DB</c> environment variable overrides it (visual-check tooling).</summary>
  public static string DefaultDbPath() {
    if (Environment.GetEnvironmentVariable("ANYWHERE_DB") is { Length: > 0 } overridePath) return overridePath;
    string dir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Anywhere");
    Directory.CreateDirectory(dir);
    return Path.Combine(dir, "acp-client.db");
  }

  protected override void OnConfiguring(DbContextOptionsBuilder options)
      => options.UseSqlite($"Data Source={dbPath}");

  protected override void OnModelCreating(ModelBuilder modelBuilder) {
    modelBuilder.Entity<AgentProfile>()
        .Property(p => p.Args)
        .HasConversion(
            v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
            v => JsonSerializer.Deserialize<string[]>(v, (JsonSerializerOptions?)null) ?? Array.Empty<string>());

    modelBuilder.Entity<AgentProfile>()
        .Property(p => p.Env)
        .HasConversion(
            v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
            v => JsonSerializer.Deserialize<Dictionary<string, string>>(v, (JsonSerializerOptions?)null) ?? new());

    modelBuilder.Entity<AgentProfile>()
        .Property(p => p.Models)
        .HasConversion(
            v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
            // An empty column (rows migrated while the default was "") reads as no models.
            v => string.IsNullOrWhiteSpace(v)
              ? new List<AgentModel>()
              : JsonSerializer.Deserialize<List<AgentModel>>(v, (JsonSerializerOptions?)null) ?? new());
  }
}
