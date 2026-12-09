using Anthropic;
using Anthropic.Models.Beta.Messages;
using MediCare.Facade.Models;
using Microsoft.Extensions.Logging;

namespace MediCare.Facade.AI;

/// <summary>
/// Claude (Anthropic) as the online model, through the official Anthropic C# SDK.
/// The API key comes from configuration ("AiAssistant:ApiKey" in User Secrets / environment variable), never from code.
/// Server-side refusal fallback is turned on, so a declined request is re-served by Anthropic's recommended model.
/// </summary>
public class ClaudeAiTextProvider : IAiTextProvider
{
    private readonly AiAssistantOptions _options;
    private readonly ILogger<ClaudeAiTextProvider> _logger;
    private readonly AnthropicClient _client;

    public ClaudeAiTextProvider(AiAssistantOptions options, ILogger<ClaudeAiTextProvider> logger)
    {
        _options = options;
        _logger = logger;
        _client = new AnthropicClient
        {
            ApiKey = options.ApiKey!,
            Timeout = TimeSpan.FromSeconds(Math.Clamp(options.TimeoutSeconds, 5, 300)),
            MaxRetries = 1
        };
    }

    public string Name => $"Claude ({_options.Model})";

    public bool IsConfigured => _options.HasKey;

    public async Task<AiProviderResult> CompleteAsync(string systemPrompt, string userText, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _client.Beta.Messages.Create(new MessageCreateParams
            {
                Model = _options.Model,
                MaxTokens = Math.Clamp(_options.MaxTokens, 256, 16000),
                System = systemPrompt,
                Messages = [new BetaUserMessageParam { Content = userText }],
                Betas = ["server-side-fallback-2026-07-01"],
                Fallbacks = new Default()
            }, cancellationToken);

            if (response.StopReason == BetaStopReason.Refusal)
            {
                return AiProviderResult.Fail("The online model declined this request.", Name);
            }

            var text = string.Join("\n", response.Content
                .Select(b => b.Value)
                .OfType<BetaTextBlock>()
                .Select(t => t.Text)).Trim();

            return text.Length == 0
                ? AiProviderResult.Fail("The online model returned no text.", Name)
                : AiProviderResult.Ok(text, Name);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // Network / key / rate-limit problem: the facade falls back to the rule-based answer.
            _logger.LogWarning(ex, "Claude request failed; the rule-based answer is used.");
            return AiProviderResult.Fail("The online model is not reachable right now.", Name);
        }
    }
}
