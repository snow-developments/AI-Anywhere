using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Anywhere.Agents;
using Anywhere.Models;
using Anywhere.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class AgentModelTests : IDisposable {
  private readonly string dbPath = Path.Combine(Path.GetTempPath(), $"acp_test_{Guid.NewGuid():N}.db");
  private readonly AnywhereDbContext db;

  public AgentModelTests() {
    db = new AnywhereDbContext(dbPath);
    db.Database.EnsureCreated();
  }

  private static AgentProfile FakeProfile() => new() {
    Name = "Fake",
    Command = "python",
    Args = [Path.Combine(AppContext.BaseDirectory, "FakeAgent", "fake_agent.py")],
  };

  [Fact]
  public async Task Models_round_trip_through_the_repository() {
    var repo = new ProfileRepository(db);
    var id = await repo.InsertAsync(new AgentProfile {
      Name = "Claude Code",
      Command = "npx",
      Models = [new AgentModel("Sonnet 5.5", "claude-sonnet-5-5"), new AgentModel("Opus 5.5", "claude-opus-5-5")],
    });

    var fetched = await repo.GetAsync(id);

    Assert.Equal(["claude-sonnet-5-5", "claude-opus-5-5"], fetched!.Models.Select(m => m.Id));
    Assert.Equal("Sonnet 5.5", fetched.Models[0].Name);
  }

  [Fact]
  public async Task An_empty_models_column_reads_as_no_models() {
    var repo = new ProfileRepository(db);
    var id = await repo.InsertAsync(new AgentProfile { Name = "Old", Command = "agent" });
    await db.Database.ExecuteSqlRawAsync("UPDATE Profiles SET Models = ''");
    db.ChangeTracker.Clear();

    var fetched = await repo.GetAsync(id);

    Assert.Empty(fetched!.Models);
  }

  [Fact(Timeout = 30000)]
  public async Task Probe_connects_and_lists_the_models_the_agent_reports() {
    var result = await AgentProbe.RunAsync(FakeProfile(), TimeSpan.FromSeconds(20));

    Assert.True(result.Connected, result.Message);
    Assert.Equal("Connected. 2 models found.", result.Message);
    Assert.Equal(["fake-fast", "fake-smart"], result.Models.Select(m => m.Id));
  }

  [Fact(Timeout = 30000)]
  public async Task Probe_reports_failure_when_the_command_does_not_exist() {
    var profile = FakeProfile();
    profile.Command = "definitely-not-a-real-command-xyz";

    var result = await AgentProbe.RunAsync(profile, TimeSpan.FromSeconds(10));

    Assert.False(result.Connected);
    Assert.NotEmpty(result.Message);
  }

  [Fact(Timeout = 30000)]
  public async Task SetModelAsync_updates_the_current_model() {
    using var process = new AgentProcess(FakeProfile(), Directory.GetCurrentDirectory());
    await process.StartAsync();
    Assert.Equal("fake-fast", process.CurrentModelId);

    await process.SetModelAsync("fake-smart");

    Assert.Equal("fake-smart", process.CurrentModelId);
  }

  public void Dispose() {
    db.Dispose();
    Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
    File.Delete(dbPath);
  }
}
