using System.Globalization;
using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Referral (Task 17, FR-35).
/// A doctor refers the patient of a consultation to another doctor, or to a department of a branch
/// ("any doctor there"). The referred doctor can read the patient's records until AccessExpiresAt
/// (System Setting "Referral.AccessDays"). Status: Pending -> Accepted -> Completed, or Declined /
/// Cancelled / Expired. The patient sees their referrals and books with the referred doctor.
///
/// No new table: the Referral table was already in the database.
///   - Referral to a department only: ToDoctorId = null, ToDoctorBranchDepartmentId = one active assignment
///     of that department (it only says WHICH branch-department). The doctor who accepts becomes ToDoctorId.
///   - Decline / cancel reasons and every records view are written to the audit log (Task 14).
/// </summary>
public class ReferralFacade : IReferralFacade
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-US");

    private readonly IReferralRepository _repository;
    private readonly IConsultationFacade _consultationFacade;
    private readonly IPrescriptionFacade _prescriptionFacade;
    private readonly INotificationFacade _notificationFacade;
    private readonly ISystemSettingFacade _settings;
    private readonly IAuditLogFacade _audit;

    public ReferralFacade(
        IReferralRepository repository,
        IConsultationFacade consultationFacade,
        IPrescriptionFacade prescriptionFacade,
        INotificationFacade notificationFacade,
        ISystemSettingFacade settings,
        IAuditLogFacade audit)
    {
        _repository = repository;
        _consultationFacade = consultationFacade;
        _prescriptionFacade = prescriptionFacade;
        _notificationFacade = notificationFacade;
        _settings = settings;
        _audit = audit;
    }

    public Task<Referral?> GetByIdAsync(long referralId) => _repository.GetByIdAsync(referralId);

    public Task<IEnumerable<Referral>> GetAllAsync() => _repository.GetAllAsync();

    public Task AddAsync(Referral entity) => _repository.AddAsync(entity);

    public Task UpdateAsync(Referral entity) => _repository.UpdateAsync(entity);

    public Task DeleteAsync(long referralId) => _repository.DeleteAsync(referralId);

    // ------------------------------------------------------------------ who is looking

    public async Task<ReferralViewer> GetViewerAsync(string userId, bool isAdmin, bool isBranchManager)
    {
        var viewer = new ReferralViewer { UserId = userId, IsAdmin = isAdmin, IsBranchManager = isBranchManager };

        var doctor = await _repository.GetDoctorByUserIdAsync(userId);

        if (doctor is not null)
        {
            viewer.DoctorId = doctor.DoctorId;
            viewer.DoctorIsActive = doctor.IsActive;

            foreach (var a in doctor.DoctorBranchDepartments)
            {
                if (!viewer.AssignmentByBranchDepartment.ContainsKey(a.BranchDepartmentId))
                {
                    viewer.AssignmentByBranchDepartment[a.BranchDepartmentId] = a.DoctorBranchDepartmentId;
                    viewer.BranchDepartmentIds.Add(a.BranchDepartmentId);
                }
            }
        }

        if (isBranchManager && !isAdmin)
        {
            viewer.BranchIds = await _repository.GetActiveBranchIdsAsync(userId);
        }

        return viewer;
    }

    // ------------------------------------------------------------------ create

    public async Task<List<ReferralTargetOption>> GetTargetsAsync()
    {
        return (await _repository.GetActiveAssignmentsAsync())
            .Select(a => new ReferralTargetOption
            {
                AssignmentId = a.DoctorBranchDepartmentId,
                DoctorId = a.DoctorId,
                DoctorName = a.Doctor?.FullName ?? "",
                BranchDepartmentId = a.BranchDepartmentId,
                BranchId = a.BranchDepartment?.BranchId ?? 0,
                BranchName = a.BranchDepartment?.Branch?.BranchName ?? "",
                DepartmentName = a.BranchDepartment?.Department?.DepartmentName ?? ""
            })
            .ToList();
    }

    public Task<Consultation?> GetConsultationAsync(long consultationId) => _repository.GetConsultationAsync(consultationId);

    public async Task<ReferralResult> CreateAsync(ReferralCreateInput input, ReferralViewer viewer)
    {
        if (!viewer.IsAdmin && !(viewer.IsDoctor && viewer.DoctorIsActive))
        {
            return ReferralResult.Fail("Only a doctor can refer a patient.");
        }

        var consultation = await _repository.GetConsultationAsync(input.ConsultationId);

        if (consultation is null)
        {
            return ReferralResult.Fail("Consultation was not found.");
        }

        // A doctor refers only from their own consultation. Admin can refer for the consultation's doctor.
        if (!viewer.IsAdmin && consultation.DoctorId != viewer.DoctorId)
        {
            return ReferralResult.Fail("You can refer a patient only from your own consultation.");
        }

        var reason = input.Reason?.Trim() ?? "";
        var summary = string.IsNullOrWhiteSpace(input.ClinicalSummary) ? null : input.ClinicalSummary.Trim();

        if (reason.Length < ReferralRules.MinReasonLength)
        {
            return ReferralResult.Fail($"Write the reason for the referral (at least {ReferralRules.MinReasonLength} characters).");
        }

        if (reason.Length > ReferralRules.MaxReasonLength)
        {
            return ReferralResult.Fail($"Reason is too long (max {ReferralRules.MaxReasonLength} characters).");
        }

        if (summary is not null && summary.Length > ReferralRules.MaxSummaryLength)
        {
            return ReferralResult.Fail($"Clinical summary is too long (max {ReferralRules.MaxSummaryLength} characters).");
        }

        // The target must be an active department (and doctor) right now.
        var targets = (await GetTargetsAsync()).Where(t => t.BranchDepartmentId == input.ToBranchDepartmentId).ToList();

        if (targets.Count == 0)
        {
            return ReferralResult.Fail("Choose a department that has an active doctor.");
        }

        var fromAssignmentId = consultation.Appointment?.ScheduleSlot?.DoctorBranchDepartmentId;
        ReferralTargetOption target;
        int? toDoctorId;

        if (input.ToAssignmentId.HasValue)
        {
            var chosen = targets.FirstOrDefault(t => t.AssignmentId == input.ToAssignmentId.Value);

            if (chosen is null)
            {
                return ReferralResult.Fail("The chosen doctor does not work in that department any more. Choose again.");
            }

            if (chosen.DoctorId == consultation.DoctorId)
            {
                return ReferralResult.Fail("You cannot refer a patient to the same doctor. Choose another doctor.");
            }

            target = chosen;
            toDoctorId = chosen.DoctorId;
        }
        else
        {
            // "Any doctor of the department": must have a doctor other than the referring one.
            var others = targets.Where(t => t.DoctorId != consultation.DoctorId).ToList();

            if (others.Count == 0)
            {
                return ReferralResult.Fail("No other doctor works in that department. Choose another department.");
            }

            target = others[0];
            toDoctorId = null;
        }

        if (await _repository.HasOpenDuplicateAsync(consultation.ConsultationId, target.BranchDepartmentId, toDoctorId))
        {
            return ReferralResult.Fail("This patient already has an open referral from this consultation to the same place.");
        }

        var now = DateTime.Now;
        var accessDays = Math.Clamp(await _settings.GetIntAsync(SettingKeys.ReferralAccessDays), 1, ReferralRules.MaxAccessDays);

        var referral = new Referral
        {
            ReferralNo = "TMP-" + Guid.NewGuid().ToString("N"),   // unique placeholder, replaced below
            PatientId = consultation.PatientId,
            FromDoctorId = consultation.DoctorId,
            FromDoctorBranchDepartmentId = fromAssignmentId,
            ToDoctorId = toDoctorId,
            ToDoctorBranchDepartmentId = target.AssignmentId,
            ConsultationId = consultation.ConsultationId,
            Reason = reason,
            ClinicalSummary = summary,
            Status = ReferralStatus.Pending,
            AccessExpiresAt = now.AddDays(accessDays),
            CreatedAt = now
        };

        _repository.Add(referral);
        await _repository.SaveAsync();   // gives the id

        referral.ReferralNo = $"{ReferralRules.NumberPrefix}{now:yyyyMMdd}-{referral.ReferralId:D6}";
        await _repository.SaveAsync();

        var saved = await _repository.GetDetailsAsync(referral.ReferralId) ?? referral;
        await NotifyPatientAsync(NotificationType.ReferralCreated, saved, "C");

        var to = toDoctorId.HasValue ? target.DoctorName : $"{target.DepartmentName} ({target.BranchName})";
        return ReferralResult.Ok(saved,
            $"Referral {referral.ReferralNo} sent to {to}. Record access until {referral.AccessExpiresAt:dd MMM yyyy}.");
    }

    // ------------------------------------------------------------------ lists

    public async Task<List<ReferralView>> GetReceivedAsync(ReferralViewer viewer, string? status)
    {
        if (!viewer.IsDoctor) return new List<ReferralView>();

        var rows = await _repository.GetReceivedAsync(viewer.DoctorId!.Value, viewer.BranchDepartmentIds,
            StatusFilter(status), ReferralRules.MaxListRows);

        // A doctor never "receives" their own referral (department referral to their own department).
        return Views(rows.Where(r => r.FromDoctorId != viewer.DoctorId), viewer, status);
    }

    public async Task<List<ReferralView>> GetSentAsync(ReferralViewer viewer, string? status)
    {
        if (!viewer.IsDoctor) return new List<ReferralView>();

        var rows = await _repository.GetSentAsync(viewer.DoctorId!.Value, StatusFilter(status), ReferralRules.MaxListRows);
        return Views(rows, viewer, status);
    }

    public async Task<List<ReferralView>> SearchAsync(ReferralViewer viewer, string? status, string? text)
    {
        if (!viewer.IsAdmin && !viewer.IsBranchManager) return new List<ReferralView>();

        IReadOnlyCollection<int>? branches = viewer.IsAdmin ? null : viewer.BranchIds;

        var rows = await _repository.SearchAsync(branches, StatusFilter(status), text, ReferralRules.MaxListRows);
        return Views(rows, viewer, status);
    }

    public async Task<List<ReferralView>> GetForConsultationAsync(long consultationId, ReferralViewer viewer)
    {
        var rows = await _repository.GetForConsultationAsync(consultationId);
        return Views(rows, viewer, null);
    }

    public async Task<int> CountPendingAsync(ReferralViewer viewer)
    {
        if (!viewer.IsDoctor) return 0;
        return await _repository.CountPendingReceivedAsync(viewer.DoctorId!.Value, viewer.BranchDepartmentIds);
    }

    public async Task<List<ReferralView>> GetForPatientAsync(int patientId)
    {
        var now = DateTime.Now;

        return (await _repository.GetForPatientAsync(patientId))
            .Select(r => new ReferralView { Referral = r, DisplayStatus = ReferralText.Status(r, now) })
            .ToList();
    }

    // ------------------------------------------------------------------ one referral

    public async Task<ReferralView?> GetViewAsync(long referralId, ReferralViewer viewer)
    {
        var referral = await _repository.GetDetailsAsync(referralId);

        if (referral is null) return null;

        var view = BuildView(referral, viewer, DateTime.Now);
        return CanSee(view, viewer) ? view : null;
    }

    public async Task<List<ReferralHistoryItem>> GetHistoryAsync(long referralId)
    {
        var audits = await _repository.GetAuditsAsync(referralId, 50);
        var names = await _repository.GetUserNamesAsync(audits.Where(a => a.UserId != null).Select(a => a.UserId!).ToList());

        return audits.Select(a => new ReferralHistoryItem
        {
            At = a.CreatedAt,
            Action = HistoryText(a.Action),
            User = a.UserId is not null && names.TryGetValue(a.UserId, out var n) ? n : AuditRules.SystemUser,
            Details = HistoryDetails(a)
        }).ToList();
    }

    public async Task<ReferralRecords?> GetRecordsAsync(long referralId, ReferralViewer viewer, string? ipAddress, string? userAgent)
    {
        var view = await GetViewAsync(referralId, viewer);

        if (view is null || !view.CanOpenRecords) return null;

        var r = view.Referral;
        var history = await _consultationFacade.GetPatientHistoryAsync(r.PatientId);

        if (history is null) return null;

        // Relevant records: finalized visits, plus the visit the referral was made from (even if still in progress).
        history.Visits = history.Visits
            .Where(v => v.Consultation.Status == ConsultationStatus.Completed || v.Consultation.ConsultationId == r.ConsultationId)
            .ToList();

        var prescriptions = (await _prescriptionFacade.GetForPatientAsync(r.PatientId, finalizedOnly: true))
            .Where(p => p.Status != PrescriptionStatus.Draft)
            .ToList();

        // Every look at the records is written to the audit log (who, when, IP), with the branch for the Branch Manager.
        await _audit.LogAsync(viewer.UserId, ReferralAudit.RecordsViewed, ReferralAudit.EntityName, r.ReferralId.ToString(),
            WithBranch(new Dictionary<string, object?>
            {
                ["ReferralNo"] = r.ReferralNo,
                ["PatientId"] = r.PatientId,
                ["AccessExpiresAt"] = r.AccessExpiresAt
            }, r), ipAddress, userAgent);

        return new ReferralRecords
        {
            View = view,
            History = history,
            Prescriptions = prescriptions,
            Allergies = await _prescriptionFacade.GetKnownAllergiesAsync(r.PatientId)
        };
    }

    // ------------------------------------------------------------------ status changes

    public async Task<ReferralResult> AcceptAsync(long referralId, ReferralViewer viewer)
    {
        var (referral, view, error) = await LoadForChangeAsync(referralId, viewer);
        if (error is not null) return ReferralResult.Fail(error);

        if (!view!.CanAccept)
        {
            return ReferralResult.Fail(Why(view, "accepted"));
        }

        // Department referral: the doctor who accepts becomes the referred doctor (their assignment in that department).
        if (referral!.ToDoctorId is null)
        {
            var bdId = referral.ToDoctorBranchDepartment?.BranchDepartmentId ?? 0;

            if (!viewer.AssignmentByBranchDepartment.TryGetValue(bdId, out var myAssignmentId))
            {
                return ReferralResult.Fail("You do not work in this department.");
            }

            referral.ToDoctorId = viewer.DoctorId;
            referral.ToDoctorBranchDepartmentId = myAssignmentId;
        }

        referral.Status = ReferralStatus.Accepted;
        await _repository.SaveAsync();

        var saved = await _repository.GetDetailsAsync(referralId) ?? referral;
        await NotifyPatientAsync(NotificationType.ReferralAccepted, saved, "A");

        return ReferralResult.Ok(saved, $"Referral {saved.ReferralNo} accepted. The patient can now book a visit with you.");
    }

    public async Task<ReferralResult> DeclineAsync(long referralId, string reason, ReferralViewer viewer, string? ipAddress, string? userAgent)
    {
        var (referral, view, error) = await LoadForChangeAsync(referralId, viewer);
        if (error is not null) return ReferralResult.Fail(error);

        if (!view!.CanDecline)
        {
            return ReferralResult.Fail(Why(view, "declined"));
        }

        reason = reason?.Trim() ?? "";

        if (reason.Length < ReferralRules.MinDeclineReasonLength || reason.Length > ReferralRules.MaxDeclineReasonLength)
        {
            return ReferralResult.Fail($"Write why you decline ({ReferralRules.MinDeclineReasonLength} to {ReferralRules.MaxDeclineReasonLength} characters).");
        }

        referral!.Status = ReferralStatus.Declined;
        await _repository.SaveAsync();

        await _audit.LogAsync(viewer.UserId, "ReferralDeclined", ReferralAudit.EntityName, referralId.ToString(),
            WithBranch(new Dictionary<string, object?> { ["Reason"] = reason }, referral), ipAddress, userAgent);

        return ReferralResult.Ok(referral, $"Referral {referral.ReferralNo} declined. The referring doctor can see your reason.");
    }

    public async Task<ReferralResult> CompleteAsync(long referralId, ReferralViewer viewer)
    {
        var (referral, view, error) = await LoadForChangeAsync(referralId, viewer);
        if (error is not null) return ReferralResult.Fail(error);

        if (!view!.CanComplete)
        {
            return ReferralResult.Fail(Why(view, "completed"));
        }

        referral!.Status = ReferralStatus.Completed;
        await _repository.SaveAsync();

        return ReferralResult.Ok(referral, $"Referral {referral.ReferralNo} completed. Record access has ended.");
    }

    public async Task<ReferralResult> CancelAsync(long referralId, string? reason, ReferralViewer viewer, string? ipAddress, string? userAgent)
    {
        var (referral, view, error) = await LoadForChangeAsync(referralId, viewer);
        if (error is not null) return ReferralResult.Fail(error);

        if (!view!.CanCancel)
        {
            return ReferralResult.Fail(Why(view, "cancelled"));
        }

        reason = reason?.Trim();
        if (reason is { Length: > ReferralRules.MaxDeclineReasonLength }) reason = reason[..ReferralRules.MaxDeclineReasonLength];

        referral!.Status = ReferralStatus.Cancelled;
        await _repository.SaveAsync();

        await _audit.LogAsync(viewer.UserId, "ReferralCancelled", ReferralAudit.EntityName, referralId.ToString(),
            WithBranch(new Dictionary<string, object?> { ["Reason"] = string.IsNullOrEmpty(reason) ? null : reason }, referral),
            ipAddress, userAgent);

        return ReferralResult.Ok(referral, $"Referral {referral.ReferralNo} cancelled.");
    }

    // ------------------------------------------------------------------ background job + patient history rule

    public async Task<int> ExpireOverdueAsync()
    {
        var overdue = await _repository.GetOverdueAsync(DateTime.Now, 500);

        foreach (var r in overdue)
        {
            r.Status = ReferralStatus.Expired;
        }

        if (overdue.Count > 0)
        {
            await _repository.SaveAsync();   // audit interceptor writes "ReferralStatusChanged" (user = System)
        }

        return overdue.Count;
    }

    public async Task<bool> DoctorCanSeePatientAsync(string userId, int patientId)
    {
        var doctor = await _repository.GetDoctorByUserIdAsync(userId);

        if (doctor is null) return true;

        if (await _repository.HasConsultationWithPatientAsync(doctor.DoctorId, patientId)) return true;

        var bdIds = doctor.DoctorBranchDepartments.Select(a => a.BranchDepartmentId).Distinct().ToList();
        return await _repository.HasOpenReferralAccessAsync(doctor.DoctorId, bdIds, patientId, DateTime.Now);
    }

    // ------------------------------------------------------------------ helpers

    private static string? StatusFilter(string? status)
    {
        // "Expired" also has to find open rows past their end (shown as Expired), so filter those in memory.
        if (status == ReferralStatus.Expired) return null;
        return ReferralStatus.All.Contains(status) ? status : null;
    }

    private static List<ReferralView> Views(IEnumerable<Referral> rows, ReferralViewer viewer, string? status)
    {
        var now = DateTime.Now;
        var views = rows.Select(r => BuildView(r, viewer, now));

        if (ReferralStatus.All.Contains(status))
        {
            views = views.Where(v => v.DisplayStatus == status);
        }

        return views.ToList();
    }

    private static ReferralView BuildView(Referral r, ReferralViewer viewer, DateTime now)
    {
        var displayStatus = ReferralText.Status(r, now);
        var accessActive = ReferralStatus.IsOpen(displayStatus);

        var referring = viewer.IsDoctor && r.FromDoctorId == viewer.DoctorId;
        var toBd = r.ToDoctorBranchDepartment?.BranchDepartmentId;
        var referred = viewer.IsDoctor && !referring &&
                       (r.ToDoctorId == viewer.DoctorId ||
                        (r.ToDoctorId is null && toBd.HasValue && viewer.BranchDepartmentIds.Contains(toBd.Value)));
        var activeDoctor = referred && viewer.DoctorIsActive;

        return new ReferralView
        {
            Referral = r,
            DisplayStatus = displayStatus,
            IsReferringDoctor = referring,
            IsReferredDoctor = referred,
            AccessActive = accessActive,
            CanOpenRecords = accessActive && (activeDoctor || viewer.IsAdmin),
            CanAccept = activeDoctor && displayStatus == ReferralStatus.Pending,
            CanDecline = activeDoctor && displayStatus == ReferralStatus.Pending,
            CanComplete = activeDoctor && displayStatus == ReferralStatus.Accepted && r.ToDoctorId == viewer.DoctorId,
            CanCancel = (referring || viewer.IsAdmin) && displayStatus == ReferralStatus.Pending
        };
    }

    private static bool CanSee(ReferralView view, ReferralViewer viewer)
    {
        if (viewer.IsAdmin || view.IsReferringDoctor || view.IsReferredDoctor) return true;

        if (viewer.IsBranchManager)
        {
            var r = view.Referral;
            var from = r.FromDoctorBranchDepartment?.BranchDepartment?.BranchId;
            var to = r.ToDoctorBranchDepartment?.BranchDepartment?.BranchId;
            return (from.HasValue && viewer.BranchIds.Contains(from.Value)) || (to.HasValue && viewer.BranchIds.Contains(to.Value));
        }

        return false;
    }

    private async Task<(Referral? Referral, ReferralView? View, string? Error)> LoadForChangeAsync(long referralId, ReferralViewer viewer)
    {
        var referral = await _repository.GetForUpdateAsync(referralId);

        if (referral is null) return (null, null, "Referral was not found.");

        var view = BuildView(referral, viewer, DateTime.Now);

        if (!CanSee(view, viewer)) return (null, null, "Referral was not found.");

        return (referral, view, null);
    }

    private static string Why(ReferralView view, string verb)
    {
        if (view.DisplayStatus == ReferralStatus.Expired) return "This referral has expired. Ask the referring doctor for a new one.";
        return $"This referral is {view.DisplayStatus} and cannot be {verb} by you.";
    }

    // Adds "_branch" (the referred-to branch, else the referring branch) so a Branch Manager can find the audit row.
    private static Dictionary<string, object?> WithBranch(Dictionary<string, object?> values, Referral r)
    {
        var branchId = r.ToDoctorBranchDepartment?.BranchDepartment?.BranchId
                       ?? r.FromDoctorBranchDepartment?.BranchDepartment?.BranchId;

        if (branchId.HasValue) values[AuditRules.BranchKey] = branchId.Value;
        return values;
    }

    private async Task NotifyPatientAsync(string type, Referral r, string suffix)
    {
        try
        {
            if (!await _settings.GetBoolAsync(SettingKeys.ReferralNotifyPatient)) return;

            var bd = r.ToDoctorBranchDepartment?.BranchDepartment;

            var values = new Dictionary<string, string?>
            {
                [NotificationPlaceholder.ReferralNo] = r.ReferralNo,
                [NotificationPlaceholder.FromDoctorName] = r.FromDoctor?.FullName,
                [NotificationPlaceholder.DoctorName] = r.ToDoctor?.FullName ?? "a doctor",
                [NotificationPlaceholder.Department] = bd?.Department?.DepartmentName,
                [NotificationPlaceholder.BranchName] = bd?.Branch?.BranchName,
                [NotificationPlaceholder.BranchPhone] = bd?.Branch?.Phone,
                [NotificationPlaceholder.Date] = r.AccessExpiresAt?.ToString(NotificationRules.DateFormat, Culture)
            };

            // Reason / clinical summary are never put in an SMS or email (private).
            await _notificationFacade.QueueForPatientAsync(type, r.PatientId, values, $"REF{r.ReferralId}{suffix}");
        }
        catch
        {
            // A notification problem must never undo the referral. The delivery log shows failures.
        }
    }

    private static string HistoryText(string action) => action switch
    {
        "ReferralCreated" => "Referral made",
        "ReferralUpdated" => "Referral updated",
        "ReferralStatusChanged" => "Status changed",
        "ReferralDeclined" => "Declined",
        "ReferralCancelled" => "Cancelled",
        ReferralAudit.RecordsViewed => "Records opened",
        _ => action
    };

    private static string? HistoryDetails(AuditLog a)
    {
        if (string.IsNullOrEmpty(a.NewValues)) return null;

        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(a.NewValues);
            var root = doc.RootElement;

            if (root.TryGetProperty("Status", out var status))
            {
                var old = "";
                if (!string.IsNullOrEmpty(a.OldValues))
                {
                    using var oldDoc = System.Text.Json.JsonDocument.Parse(a.OldValues);
                    if (oldDoc.RootElement.TryGetProperty("Status", out var o)) old = o.GetString() + " → ";
                }
                return old + status.GetString();
            }

            if (root.TryGetProperty("Reason", out var reason) && reason.ValueKind == System.Text.Json.JsonValueKind.String
                && a.Action != "ReferralCreated")
            {
                return "Reason: " + reason.GetString();
            }
        }
        catch (System.Text.Json.JsonException)
        {
            // Old / hand-written row: show nothing extra.
        }

        return null;
    }
}
