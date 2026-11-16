namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.InsuranceClaim in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class InsuranceClaim
{
    public long InsuranceClaimId { get; set; }
    public string ClaimNo { get; set; } = string.Empty;
    public long InvoiceId { get; set; }
    public long InsurancePolicyId { get; set; }
    public decimal ClaimedAmount { get; set; }
    public decimal ApprovedAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? SubmittedAt { get; set; }
    public DateTime? SettledAt { get; set; }
    public string? Notes { get; set; }
}
