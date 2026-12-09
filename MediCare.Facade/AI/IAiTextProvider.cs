using MediCare.Facade.Models;

namespace MediCare.Facade.AI;

/// <summary>
/// An online language model. The assistant always works without one (rule-based answers);
/// when a provider is configured AND the "Use the online AI model" setting is On, the provider writes the answer
/// from the same facts. If the provider fails, the rule-based answer is used.
/// </summary>
public interface IAiTextProvider
{
    // Shown in the log, e.g. "Claude (claude-opus-5-5)".
    string Name { get; }

    // False = no key / provider "None": never called.
    bool IsConfigured { get; }

    Task<AiProviderResult> CompleteAsync(string systemPrompt, string userText, CancellationToken cancellationToken = default);
}

/// <summary>Used when no online model is configured. Never called by the facade (IsConfigured = false).</summary>
public class NoAiTextProvider : IAiTextProvider
{
    public string Name => "None";
    public bool IsConfigured => false;

    public Task<AiProviderResult> CompleteAsync(string systemPrompt, string userText, CancellationToken cancellationToken = default)
        => Task.FromResult(AiProviderResult.Fail("No online AI model is configured.", Name));
}
