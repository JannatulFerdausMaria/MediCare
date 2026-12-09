using MediCare.Entities;

namespace MediCare.DataAccess.Models;

/// <summary>
/// Filter for the AI usage log (Task 16). Dates are whole days: From 00:00 up to the end of To.
/// </summary>
public class AiLogQuery
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public string? Purpose { get; set; }
    public string? Status { get; set; }
    public string? Role { get; set; }
    public string? User { get; set; }       // name or e-mail, part of it
    public long? ConsultationId { get; set; }
    public int Skip { get; set; }
    public int Take { get; set; } = 50;

    public DateTime Start => From.Date;
    public DateTime End => To.Date.AddDays(1);   // exclusive
}

/// <summary>One AI log row with the name / e-mail of the user and of the approver (no tracking).</summary>
public class AiLogRow
{
    public AIInteractionLog Log { get; set; } = null!;
    public string? UserName { get; set; }
    public string? UserEmail { get; set; }
    public string? ApprovedByName { get; set; }
}

/// <summary>Count of AI requests by one key (purpose, status, role).</summary>
public class AiCountRow
{
    public string Key { get; set; } = string.Empty;
    public int Count { get; set; }
}
