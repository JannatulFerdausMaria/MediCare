using MediCare.Entities;

namespace MediCare.Facade.Models;

/// <summary>
/// Result of a queue action (check-in, call, skip, recall, done, cancel).
/// Success = false means nothing was saved; Error tells the user why.
/// </summary>
public class QueueResult
{
    public bool Success { get; private set; }
    public string? Error { get; private set; }
    public QueueToken? Token { get; private set; }

    public static QueueResult Ok(QueueToken token) => new() { Success = true, Token = token };
    public static QueueResult Fail(string error) => new() { Success = false, Error = error };
}

/// <summary>
/// One row of the reception check-in screen: today's appointment and its token (if checked in).
/// </summary>
public class CheckInRow
{
    public Appointment Appointment { get; set; } = null!;
    public QueueToken? Token { get; set; }
}

/// <summary>
/// One doctor's queue for one day, already sorted for the queue screen.
/// </summary>
public class QueueBoard
{
    public int DoctorBranchDepartmentId { get; set; }
    public DateTime Date { get; set; }

    // The patient who is with the doctor now (status Called). Null when nobody is called.
    public QueueToken? Current { get; set; }

    // In calling order: Urgent first, then by token number.
    public List<QueueToken> Waiting { get; set; } = new();
    public List<QueueToken> Skipped { get; set; } = new();
    public List<QueueToken> Completed { get; set; } = new();
    public List<QueueToken> Cancelled { get; set; } = new();

    public int Total => (Current is null ? 0 : 1) + Waiting.Count + Skipped.Count + Completed.Count;
}

/// <summary>
/// One doctor's card on the waiting-room display. Token numbers only, no patient names.
/// </summary>
public class QueueDisplayItem
{
    public int DoctorBranchDepartmentId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string BranchName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;

    public int? NowServing { get; set; }
    public bool NowServingUrgent { get; set; }
    public DateTime? CalledAt { get; set; }

    public List<int> Next { get; set; } = new();
    public int WaitingCount { get; set; }
    public int CompletedCount { get; set; }
}
