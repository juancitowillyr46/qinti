using System.ComponentModel.DataAnnotations;

namespace Qinti.Api.Infrastructure.Models;

public sealed class ModelOptions
{
    public const string Section = "Model";

    [Required]
    public Uri? Endpoint { get; set; }

    [Required]
    public string Name { get; set; } = "";

    // On a CPU the first call also loads the model.
    [Range(1, 3600)]
    public int TimeoutSeconds { get; set; } = 300;

    // Sent on every call: Ollama's default silently cuts longer conversations.
    [Range(2048, 131072)]
    public int ContextTokens { get; set; } = 8192;

    [Range(50, 4096)]
    public int MaxOutputTokens { get; set; } = 300;

    [Range(0.0, 2.0)]
    public float Temperature { get; set; }

    [Required]
    public string KeepAlive { get; set; } = "30m";

    // Ollama: a model that reasons, like qwen3.5, does so unless told not to, and its reasoning counts against
    // MaxOutputTokens; a model that cannot reason accepts false.
    public bool Think { get; set; }
}
