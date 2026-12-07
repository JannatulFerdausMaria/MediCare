using System.Threading;
using System.Threading.Tasks;
using MediCare.Facade.Models;

namespace MediCare.Facade.Interface;

/// <summary>
/// Provider-neutral SMS sender (Integration design: "ISmsSender"). The project uses the sandbox sender;
/// a real Bangladeshi SMS gateway is added later as another class, chosen in configuration.
/// </summary>
public interface ISmsSender
{
    // Saved in NotificationDelivery.ProviderName.
    string ProviderName { get; }

    Task<NotificationSendResult> SendAsync(string phone, string text, CancellationToken cancellationToken);
}

/// <summary>
/// Provider-neutral email sender (SMTP or a transactional email service later).
/// </summary>
public interface IEmailSender
{
    string ProviderName { get; }

    Task<NotificationSendResult> SendAsync(string email, string subject, string body, CancellationToken cancellationToken);
}
