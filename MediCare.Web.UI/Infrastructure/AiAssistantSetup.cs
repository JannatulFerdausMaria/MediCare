using MediCare.Facade.AI;
using MediCare.Facade.Models;

namespace MediCare.Web.UI.Infrastructure;

/// <summary>
/// Registers the MediCare AI Assistant provider (Task 16).
///  - No key (default): rule-based assistant only. Nothing is sent outside the server.
///  - "AiAssistant:Provider" = "Claude" AND "AiAssistant:ApiKey" set in User Secrets: Claude can be used
///    (the admin also turns on "Use the online AI model" in System Settings).
/// The API key is NEVER written in code or appsettings.json.
/// </summary>
public static class AiAssistantSetup
{
    public static IServiceCollection AddAiAssistant(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(AiAssistantOptions.SectionName).Get<AiAssistantOptions>() ?? new AiAssistantOptions();

        if (string.IsNullOrWhiteSpace(options.Model)) options.Model = new AiAssistantOptions().Model;

        services.AddSingleton(options);

        // Task 28: question limit of the chat box.
        services.AddSingleton<ChatBoxLimiter>();

        if (options.UsesClaude)
        {
            services.AddSingleton<IAiTextProvider, ClaudeAiTextProvider>();
        }
        else
        {
            services.AddSingleton<IAiTextProvider, NoAiTextProvider>();
        }

        return services;
    }
}
