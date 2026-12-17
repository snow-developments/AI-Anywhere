using Anywhere.Models;

namespace Anywhere.Agents;

public sealed record ProbeResult(bool Connected, string Message, IReadOnlyList<AgentModel> Models);

/// <summary>
/// Test Connection: launches the profile's agent for real, completes the ACP
/// handshake plus <c>session/new</c>, reports the models it lists, then tears it down.
/// </summary>
public static class AgentProbe {
  public static async Task<ProbeResult> RunAsync(AgentProfile profile, TimeSpan timeout) {
    var cwd = Directory.Exists(profile.WorkingDir)
      ? profile.WorkingDir!
      : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    using var agent = new AgentProcess(profile, cwd);
    var stderr = new List<string>();
    agent.OnProtocolWarning += line => { lock (stderr) stderr.Add(line); };
    try {
      await agent.StartAsync().WaitAsync(timeout);
      var n = agent.AvailableModels.Count;
      return new ProbeResult(true,
        n == 0 ? "Connected. Agent lists no models." : $"Connected. {n} model{(n == 1 ? "" : "s")} found.",
        agent.AvailableModels);
    } catch (TimeoutException) {
      return new ProbeResult(false, $"No answer within {timeout.TotalSeconds:0}s.{Tail(stderr)}", []);
    } catch (Exception ex) {
      return new ProbeResult(false, $"{ex.Message}{Tail(stderr)}", []);
    }
  }

  private static string Tail(List<string> stderr) {
    lock (stderr) return stderr.Count == 0 ? "" : $" {stderr[^1]}";
  }
}
