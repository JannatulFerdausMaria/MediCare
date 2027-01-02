using MediCare.DataAccess.Interface;
using MediCare.Framework;

namespace MediCare.Facade.Implementation;

/// <summary>
/// The AppointmentWaitlist table can have a CHECK constraint on Status (the table was made by SQL, not by a migration).
/// This class reads the allowed words once and saves each of our statuses as the closest allowed word,
/// so no database change is needed. No constraint = our own words are used.
/// </summary>
public sealed class WaitlistStatusMap
{
    private static readonly Dictionary<string, string[]> Candidates = new()
    {
        [WaitlistStatus.Waiting] = new[] { WaitlistStatus.Waiting, "Active", "Pending", "Open", "Queued" },
        [WaitlistStatus.Notified] = new[] { WaitlistStatus.Notified, "Offered", "Contacted", "Held" },
        [WaitlistStatus.Booked] = new[] { WaitlistStatus.Booked, "Accepted", "Converted", "Confirmed", "Fulfilled", "Completed" },
        [WaitlistStatus.Cancelled] = new[] { WaitlistStatus.Cancelled, "Canceled", "Removed", "Withdrawn", "Closed", "Declined", "Expired" },
        [WaitlistStatus.Expired] = new[] { WaitlistStatus.Expired, "NoResponse", "TimedOut", "Cancelled", "Canceled", "Closed" },
        [WaitlistStatus.Declined] = new[] { WaitlistStatus.Declined, "Rejected", "Cancelled", "Canceled", "Expired", "Closed" }
    };

    private static WaitlistStatusMap? _cached;

    private readonly Dictionary<string, string> _toDb = new();
    private readonly Dictionary<string, string> _fromDb = new(StringComparer.OrdinalIgnoreCase);

    public WaitlistStatusMap(IReadOnlyCollection<string>? allowed)
    {
        foreach (var (status, words) in Candidates)
        {
            var word = allowed is null
                ? status
                : words.Select(w => allowed.FirstOrDefault(a => string.Equals(a, w, StringComparison.OrdinalIgnoreCase)))
                       .FirstOrDefault(a => a is not null) ?? status;

            _toDb[status] = word;
            _fromDb.TryAdd(word, status);
        }
    }

    public static async Task<WaitlistStatusMap> LoadAsync(IAppointmentWaitlistRepository repository)
        => _cached ??= new WaitlistStatusMap(await repository.GetAllowedStatusesAsync());

    // Our status -> the word saved in the table.
    public string ToDb(string status) => _toDb.TryGetValue(status, out var word) ? word : status;

    // The word in the table -> our status.
    public string FromDb(string word) => _fromDb.TryGetValue(word, out var status) ? status : word;

    public string[] OpenDb => new[] { ToDb(WaitlistStatus.Waiting), ToDb(WaitlistStatus.Notified) };
}
