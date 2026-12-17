namespace Anywhere.Models;

/// <summary>A model an agent can run: display <see cref="Name"/> plus the agent's own <see cref="Id"/>.</summary>
public sealed record AgentModel(string Name, string Id);
