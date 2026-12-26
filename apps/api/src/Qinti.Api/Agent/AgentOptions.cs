using System.ComponentModel.DataAnnotations;

namespace Qinti.Api.Agent;

public sealed class AgentOptions
{
    public const string Section = "Agent";

    // Each call costs: with Claude, money; with Ollama on a CPU, about half a minute.
    [Range(1, 20)]
    public int MaxModelCalls { get; set; } = 5;

    [Range(0, 200)]
    public int HistoryMessages { get; set; } = 20;

    // A customer's texts in a row get a single answer once they stop writing for this long.
    [Range(0, 30)]
    public int WaitForMoreSeconds { get; set; } = 5;
}
