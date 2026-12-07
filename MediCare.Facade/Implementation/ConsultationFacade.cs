using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Consultation engine (FR-27 to FR-30).
/// Rules:
///  - A consultation is opened from a Called queue token. One consultation per appointment
///    (unique index on Consultation.AppointmentId). A walk-in token first gets a "WalkIn" visit
///    appointment (AppointmentNo = WALKIN-{tokenId}, IsSlotReserved = false, so it never takes a slot place).
///  - While InProgress, notes are Draft and can be changed. Vitals are added as new rows.
///  - Finalize: Chief Complaint and Diagnosis are required. All notes become Final, consultation Completed.
///  - After finalize nothing is overwritten. An amendment keeps the old version (Superseded) and adds a
///    new version (PreviousVersionId -> old, VersionNumber + 1). The reason goes to AuditLog.
/// </summary>
public class ConsultationFacade : IConsultationFacade
{
    private const string WalkInPrefix = "WALKIN-";

    private readonly IConsultationRepository _repository;
    private readonly IQueueTokenRepository _queueRepository;
    private readonly IQueueTokenFacade _queueFacade;
    private readonly IAppointmentFacade _appointmentFacade;
    private readonly IPatientRepository _patientRepository;
    private readonly IDoctorRepository _doctorRepository;

    public ConsultationFacade(
        IConsultationRepository repository,
        IQueueTokenRepository queueRepository,
        IQueueTokenFacade queueFacade,
        IAppointmentFacade appointmentFacade,
        IPatientRepository patientRepository,
        IDoctorRepository doctorRepository)
    {
        _repository = repository;
        _queueRepository = queueRepository;
        _queueFacade = queueFacade;
        _appointmentFacade = appointmentFacade;
        _patientRepository = patientRepository;
        _doctorRepository = doctorRepository;
    }

    // ---------------- Basic CRUD (kept from the generated facade) ----------------

    public Task<Consultation?> GetByIdAsync(long consultationId) => _repository.GetByIdAsync(consultationId);
    public Task<IEnumerable<Consultation>> GetAllAsync() => _repository.GetAllAsync();
    public Task AddAsync(Consultation entity) => _repository.AddAsync(entity);
    public Task UpdateAsync(Consultation entity) => _repository.UpdateAsync(entity);
    public Task DeleteAsync(long consultationId) => _repository.DeleteAsync(consultationId);

    // ---------------- Open (FR-27) ----------------

    public async Task<ConsultationResult> OpenFromTokenAsync(long queueTokenId, string userId)
    {
        var token = await _queueRepository.GetDetailsAsync(queueTokenId);

        if (token is null)
        {
            return ConsultationResult.Fail("Token not found.");
        }

        var existing = await FindForTokenAsync(token);

        if (existing is not null)
        {
            return ConsultationResult.Ok(existing);
        }

        if (token.Status == QueueStatus.Completed)
        {
            return ConsultationResult.Fail(
                $"Token #{token.TokenNumber} was marked Done without a consultation, so there is nothing to open.");
        }

        if (token.Status != QueueStatus.Called)
        {
            return ConsultationResult.Fail(
                $"Token #{token.TokenNumber} is {token.Status}. Call the patient first, then open the consultation.");
        }

        var today = DateTime.Today;

        if (token.TokenDate.Date != today)
        {
            return ConsultationResult.Fail("This token is from another day.");
        }

        var assignment = token.DoctorBranchDepartment;
        var doctor = assignment?.Doctor;

        if (assignment is null || doctor is null)
        {
            return ConsultationResult.Fail("Doctor not found for this token.");
        }

        // Walk-in: find today's slot of this doctor for the visit record (outside the transaction,
        // because it may save missing slot rows itself).
        long? walkInSlotId = null;

        if (token.AppointmentId is null)
        {
            var slots = await _appointmentFacade.GetBookableSlotsAsync(assignment.DoctorBranchDepartmentId, today, 1);
            var nowTime = DateTime.Now.TimeOfDay;

            var slot = slots.FirstOrDefault(s => s.StartTime <= nowTime && nowTime < s.EndTime)
                       ?? slots.Where(s => s.StartTime <= nowTime).OrderByDescending(s => s.StartTime).FirstOrDefault()
                       ?? slots.OrderBy(s => s.StartTime).FirstOrDefault();

            if (slot is null)
            {
                return ConsultationResult.Fail($"{doctor.FullName} has no schedule today, so a walk-in visit cannot be recorded.");
            }

            walkInSlotId = slot.ScheduleSlotId;
        }

        try
        {
            return await _repository.RunInTransactionAsync(async () =>
            {
                var now = DateTime.Now;

                // Lock the token: a second click waits here, then finds the consultation made by the first.
                var locked = await _repository.LockTokenAsync(queueTokenId);

                if (locked is null || locked.Status != QueueStatus.Called)
                {
                    return ConsultationResult.Fail("The token changed meanwhile. Please reload the queue.");
                }

                var again = await FindForTokenAsync(token);

                if (again is not null)
                {
                    return ConsultationResult.Ok(again);
                }

                var consultation = new Consultation
                {
                    PatientId = token.PatientId,
                    DoctorId = doctor.DoctorId,
                    StartedAt = now,
                    Status = ConsultationStatus.InProgress,
                    CreatedAt = now
                };

                if (token.AppointmentId.HasValue)
                {
                    consultation.AppointmentId = token.AppointmentId.Value;
                }
                else
                {
                    var visit = new Appointment
                    {
                        AppointmentNo = WalkInPrefix + queueTokenId,
                        PatientId = token.PatientId,
                        ScheduleSlotId = walkInSlotId!.Value,
                        AppointmentType = AppointmentTypes.WalkIn,
                        Status = AppointmentStatus.Completed,
                        ConsultationFee = doctor.ConsultationFee,
                        PaymentRequired = false,
                        IsSlotReserved = false,
                        BookingSource = BookingSources.WalkIn,
                        BookedByUserId = userId,
                        CreatedAt = now
                    };

                    visit.AppointmentStatusHistories.Add(new AppointmentStatusHistory
                    {
                        OldStatus = null,
                        NewStatus = AppointmentStatus.Completed,
                        ChangedByUserId = userId,
                        ChangedAt = now,
                        Reason = $"Walk-in visit. Consultation opened from token #{token.TokenNumber}"
                    });

                    _repository.Add(visit);
                    consultation.Appointment = visit;
                }

                _repository.Add(consultation);
                await _repository.SaveAsync();

                return ConsultationResult.Ok(consultation, "Consultation started.");
            });
        }
        catch (DbUpdateException)
        {
            // Unique index (AppointmentId / AppointmentNo) stopped a duplicate: open the one that exists.
            var made = await FindForTokenAsync(token);

            return made is not null
                ? ConsultationResult.Ok(made)
                : ConsultationResult.Fail("Could not start the consultation. Please try again.");
        }
    }

    // ---------------- Read ----------------

    public async Task<ConsultationDetails?> GetDetailsAsync(long consultationId)
    {
        var consultation = await _repository.GetDetailsAsync(consultationId);

        if (consultation is null)
        {
            return null;
        }

        var list = await BuildDetailsAsync(new List<Consultation> { consultation });
        var details = list[0];
        details.Token = await FindTokenAsync(consultation);
        return details;
    }

    public Task<List<Consultation>> SearchAsync(DateTime? date, string? status, string? doctorUserId)
        => _repository.SearchAsync(date, status, doctorUserId);

    public async Task<PatientHistory?> GetPatientHistoryAsync(int patientId)
    {
        var patient = await _patientRepository.GetByIdAsync(patientId);

        if (patient is null)
        {
            return null;
        }

        var consultations = await _repository.GetPatientHistoryAsync(patientId);

        return new PatientHistory
        {
            Patient = patient,
            Visits = await BuildDetailsAsync(consultations)
        };
    }

    public async Task<bool> IsLinkedDoctorAsync(string userId)
    {
        return (await _doctorRepository.GetAllAsync()).Any(d => d.UserId == userId);
    }

    // ---------------- Draft notes + vitals (FR-28) ----------------

    public async Task<ConsultationResult> SaveDraftAsync(long consultationId, IDictionary<string, string?> notes,
                                                         DateTime? followUpDate, string userId)
    {
        foreach (var pair in notes)
        {
            if (!ClinicalNoteType.All.Contains(pair.Key))
            {
                return ConsultationResult.Fail("Unknown note type.");
            }

            if ((pair.Value?.Trim().Length ?? 0) > ConsultationRules.MaxNoteLength)
            {
                return ConsultationResult.Fail($"{ClinicalNoteType.Label(pair.Key)} is too long (max {ConsultationRules.MaxNoteLength} characters).");
            }
        }

        var followUpError = CheckFollowUp(followUpDate);

        if (followUpError is not null)
        {
            return ConsultationResult.Fail(followUpError);
        }

        return await SafeAsync(async () =>
        {
            var consultation = await _repository.GetForUpdateAsync(consultationId);

            if (consultation is null)
            {
                return ConsultationResult.Fail("Consultation not found.");
            }

            if (consultation.Status != ConsultationStatus.InProgress)
            {
                return ConsultationResult.Fail("This consultation is finalized. Use Amend to change a note.");
            }

            var now = DateTime.Now;

            foreach (var pair in notes)
            {
                var text = pair.Value?.Trim() ?? "";
                var draft = consultation.ClinicalNotes.FirstOrDefault(n => n.NoteType == pair.Key);

                if (draft is null)
                {
                    if (text.Length > 0)
                    {
                        _repository.Add(new ClinicalNote
                        {
                            ConsultationId = consultationId,
                            AuthorUserId = userId,
                            NoteType = pair.Key,
                            Content = text,
                            VersionNumber = 1,
                            IsAiDraft = false,
                            ApprovalStatus = ClinicalNoteStatus.Draft,
                            CreatedAt = now
                        });
                    }
                }
                else if (text.Length == 0)
                {
                    // Draft only (not finalized yet), so removing it loses no record.
                    _repository.Remove(draft);
                }
                else if (draft.Content != text)
                {
                    draft.Content = text;
                    draft.AuthorUserId = userId;
                    draft.CreatedAt = now;
                }
            }

            consultation.FollowUpDate = followUpDate?.Date;

            await _repository.SaveAsync();
            return ConsultationResult.Ok(consultation, "Draft saved.");
        });
    }

    public async Task<ConsultationResult> AddVitalsAsync(long consultationId, VitalInput input, string userId)
    {
        var error = CheckVitals(input);

        if (error is not null)
        {
            return ConsultationResult.Fail(error);
        }

        return await SafeAsync(async () =>
        {
            var consultation = await _repository.GetForUpdateAsync(consultationId);

            if (consultation is null)
            {
                return ConsultationResult.Fail("Consultation not found.");
            }

            if (consultation.Status != ConsultationStatus.InProgress)
            {
                return ConsultationResult.Fail("This consultation is finalized. Vitals cannot be added any more.");
            }

            _repository.Add(new VitalSign
            {
                ConsultationId = consultationId,
                BloodPressure = NormalizeBp(input.BloodPressure),
                Pulse = input.Pulse,
                Temperature = input.Temperature,
                SpO2 = input.SpO2,
                Weight = input.Weight,
                Height = input.Height,
                RecordedByUserId = userId,
                RecordedAt = DateTime.Now
            });

            await _repository.SaveAsync();
            return ConsultationResult.Ok(consultation, "Vitals saved.");
        });
    }

    // ---------------- Finalize (FR-28) ----------------

    public async Task<ConsultationResult> FinalizeAsync(long consultationId, string userId)
    {
        var result = await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var consultation = await _repository.GetForUpdateAsync(consultationId);

            if (consultation is null)
            {
                return ConsultationResult.Fail("Consultation not found.");
            }

            if (consultation.Status != ConsultationStatus.InProgress)
            {
                return ConsultationResult.Fail("This consultation is already finalized.");
            }

            var missing = ClinicalNoteType.RequiredToFinalize
                .Where(t => !consultation.ClinicalNotes.Any(n => n.NoteType == t && n.Content.Trim().Length > 0))
                .Select(ClinicalNoteType.Label)
                .ToList();

            if (missing.Count > 0)
            {
                return ConsultationResult.Fail($"Please write {string.Join(" and ", missing)} (and press Save Draft) before finalizing.");
            }

            var now = DateTime.Now;

            foreach (var note in consultation.ClinicalNotes.Where(n => n.ApprovalStatus == ClinicalNoteStatus.Draft))
            {
                note.ApprovalStatus = ClinicalNoteStatus.Final;
                note.ApprovedByUserId = userId;
                note.ApprovedAt = now;
            }

            consultation.Status = ConsultationStatus.Completed;
            consultation.EndedAt = now;

            await _repository.SaveAsync();
            return ConsultationResult.Ok(consultation, "Consultation finalized. Notes are locked now; use Amend for any correction.");
        }));

        if (!result.Success)
        {
            return result;
        }

        // The patient is done with the doctor: mark the queue token Done too (Task 7 engine,
        // which also completes the appointment). If it was already Done / Skipped, nothing happens.
        var token = await FindTokenAsync(result.Consultation!);

        if (token is not null && token.Status == QueueStatus.Called)
        {
            var done = await _queueFacade.CompleteAsync(token.QueueTokenId, userId);

            if (done.Success)
            {
                return ConsultationResult.Ok(result.Consultation!, result.Message + $" Token #{token.TokenNumber} marked Done.");
            }
        }

        return result;
    }

    // ---------------- Amendment (FR-29) ----------------

    public async Task<ConsultationResult> AmendAsync(long consultationId, string noteType, long? baseNoteId, string newContent,
                                                     string reason, string userId, string? ipAddress)
    {
        newContent = newContent?.Trim() ?? "";
        reason = reason?.Trim() ?? "";

        if (!ClinicalNoteType.All.Contains(noteType))
        {
            return ConsultationResult.Fail("Unknown note type.");
        }

        if (newContent.Length == 0)
        {
            return ConsultationResult.Fail("The new text cannot be empty. Write what is correct now.");
        }

        if (newContent.Length > ConsultationRules.MaxNoteLength)
        {
            return ConsultationResult.Fail($"Text is too long (max {ConsultationRules.MaxNoteLength} characters).");
        }

        if (reason.Length < ConsultationRules.MinAmendReasonLength || reason.Length > ConsultationRules.MaxAmendReasonLength)
        {
            return ConsultationResult.Fail($"Please write the reason for the amendment ({ConsultationRules.MinAmendReasonLength} to {ConsultationRules.MaxAmendReasonLength} characters).");
        }

        return await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var consultation = await _repository.GetForUpdateAsync(consultationId);

            if (consultation is null)
            {
                return ConsultationResult.Fail("Consultation not found.");
            }

            if (consultation.Status != ConsultationStatus.Completed)
            {
                return ConsultationResult.Fail("This consultation is not finalized yet. Change the draft and press Save Draft.");
            }

            var current = consultation.ClinicalNotes
                .Where(n => n.NoteType == noteType && n.ApprovalStatus == ClinicalNoteStatus.Final)
                .OrderByDescending(n => n.VersionNumber)
                .FirstOrDefault();

            // The user edited an older version: somebody amended this note after the form was opened.
            if (current?.ClinicalNoteId != baseNoteId)
            {
                return ConsultationResult.Fail(
                    $"{ClinicalNoteType.Label(noteType)} was amended by someone else while you were editing. " +
                    "Your change was NOT saved. Please read the latest version below and amend again if needed.");
            }

            if (current is not null && current.Content == newContent)
            {
                return ConsultationResult.Fail("Nothing changed. Edit the text before saving the amendment.");
            }

            // Old version becomes Superseded with one conditional UPDATE. Its text is never touched.
            if (current is not null && !await _repository.SupersedeNoteAsync(current.ClinicalNoteId))
            {
                throw new DbUpdateConcurrencyException("Note was amended by someone else.");
            }

            var now = DateTime.Now;

            var amended = new ClinicalNote
            {
                ConsultationId = consultationId,
                AuthorUserId = userId,
                PreviousVersionId = current?.ClinicalNoteId,
                NoteType = noteType,
                Content = newContent,
                VersionNumber = (current?.VersionNumber ?? 0) + 1,
                IsAiDraft = false,
                ApprovalStatus = ClinicalNoteStatus.Final,
                ApprovedByUserId = userId,
                ApprovedAt = now,
                CreatedAt = now
            };

            _repository.Add(amended);
            await _repository.SaveAsync();   // gives amended its id

            _repository.Add(new AuditLog
            {
                UserId = userId,
                Action = current is null ? "ClinicalNoteAddendum" : "ClinicalNoteAmended",
                EntityName = nameof(ClinicalNote),
                EntityId = amended.ClinicalNoteId.ToString(),
                OldValues = current is null ? null : JsonSerializer.Serialize(new
                {
                    current.ClinicalNoteId,
                    current.VersionNumber,
                    current.Content
                }),
                NewValues = JsonSerializer.Serialize(new
                {
                    amended.ClinicalNoteId,
                    amended.VersionNumber,
                    consultationId,
                    noteType,
                    Reason = reason
                }),
                IPAddress = ipAddress is { Length: > 45 } ? ipAddress[..45] : ipAddress,
                CreatedAt = now
            });

            await _repository.SaveAsync();

            return ConsultationResult.Ok(consultation, current is null
                ? $"{ClinicalNoteType.Label(noteType)} added as an addendum after finalize."
                : $"{ClinicalNoteType.Label(noteType)} amended (version {amended.VersionNumber}). The old version is kept in the history.");
        }));
    }

    // ---------------- Helpers ----------------

    private async Task<Consultation?> FindForTokenAsync(QueueToken token)
    {
        if (token.AppointmentId.HasValue)
        {
            return await _repository.GetByAppointmentAsync(token.AppointmentId.Value);
        }

        var visit = await _repository.GetAppointmentByNoAsync(WalkInPrefix + token.QueueTokenId);

        return visit is null ? null : await _repository.GetByAppointmentAsync(visit.AppointmentId);
    }

    // The queue token a consultation came from (read-only), or null.
    private async Task<QueueToken?> FindTokenAsync(Consultation consultation)
    {
        var no = consultation.Appointment?.AppointmentNo;

        if (no is null)
        {
            var appointment = await _appointmentFacade.GetByIdAsync(consultation.AppointmentId);
            no = appointment?.AppointmentNo;
        }

        if (no is not null && no.StartsWith(WalkInPrefix) && long.TryParse(no[WalkInPrefix.Length..], out var tokenId))
        {
            return await _queueRepository.GetReadOnlyAsync(tokenId);
        }

        return await _queueRepository.GetActiveForAppointmentAsync(consultation.AppointmentId);
    }

    private async Task<List<ConsultationDetails>> BuildDetailsAsync(List<Consultation> consultations)
    {
        var allNoteIds = consultations.SelectMany(c => c.ClinicalNotes).Select(n => n.ClinicalNoteId).ToList();
        var audits = await _repository.GetNoteAuditsAsync(allNoteIds);

        var reasons = new Dictionary<long, string>();

        foreach (var audit in audits)
        {
            if (long.TryParse(audit.EntityId, out var id) && audit.NewValues is not null)
            {
                try
                {
                    using var doc = JsonDocument.Parse(audit.NewValues);

                    if (doc.RootElement.TryGetProperty("Reason", out var r))
                    {
                        reasons[id] = r.GetString() ?? "";
                    }
                }
                catch (JsonException)
                {
                    // Not one of our rows; ignore.
                }
            }
        }

        return consultations.Select(c =>
        {
            var details = new ConsultationDetails
            {
                Consultation = c,
                Vitals = c.VitalSigns.OrderByDescending(v => v.RecordedAt).ToList()
            };

            foreach (var type in ClinicalNoteType.All)
            {
                var versions = c.ClinicalNotes
                    .Where(n => n.NoteType == type)
                    .OrderByDescending(n => n.VersionNumber)
                    .ThenByDescending(n => n.ClinicalNoteId)
                    .ToList();

                var current = versions.FirstOrDefault(n => n.ApprovalStatus != ClinicalNoteStatus.Superseded);

                if (current is not null)
                {
                    details.Current[type] = current;
                }

                if (versions.Count > 1)
                {
                    details.Versions[type] = versions;
                }

                foreach (var v in versions.Where(v => reasons.ContainsKey(v.ClinicalNoteId)))
                {
                    details.AmendReasons[v.ClinicalNoteId] = reasons[v.ClinicalNoteId];
                }
            }

            return details;
        }).ToList();
    }

    private static string? CheckFollowUp(DateTime? followUpDate)
    {
        if (followUpDate is null)
        {
            return null;
        }

        var date = followUpDate.Value.Date;

        if (date <= DateTime.Today)
        {
            return "Follow-up date must be after today.";
        }

        if (date > DateTime.Today.AddDays(ConsultationRules.MaxFollowUpDays))
        {
            return $"Follow-up date can be at most {ConsultationRules.MaxFollowUpDays} days ahead.";
        }

        return null;
    }

    private static readonly Regex BpPattern = new(@"^\s*(\d{2,3})\s*/\s*(\d{2,3})\s*$", RegexOptions.Compiled);

    private static string? NormalizeBp(string? bp)
    {
        if (string.IsNullOrWhiteSpace(bp))
        {
            return null;
        }

        var m = BpPattern.Match(bp);
        return m.Success ? $"{m.Groups[1].Value}/{m.Groups[2].Value}" : bp.Trim();
    }

    private static string? CheckVitals(VitalInput v)
    {
        if (string.IsNullOrWhiteSpace(v.BloodPressure) && v.Pulse is null && v.Temperature is null &&
            v.SpO2 is null && v.Weight is null && v.Height is null)
        {
            return "Please enter at least one vital sign.";
        }

        if (!string.IsNullOrWhiteSpace(v.BloodPressure))
        {
            var m = BpPattern.Match(v.BloodPressure);

            if (!m.Success)
            {
                return "Blood pressure must look like 120/80.";
            }

            var sys = int.Parse(m.Groups[1].Value);
            var dia = int.Parse(m.Groups[2].Value);

            if (sys < ConsultationRules.SystolicMin || sys > ConsultationRules.SystolicMax ||
                dia < ConsultationRules.DiastolicMin || dia > ConsultationRules.DiastolicMax || dia >= sys)
            {
                return "Blood pressure looks wrong. Please check (example 120/80).";
            }
        }

        return Range(v.Pulse, ConsultationRules.PulseMin, ConsultationRules.PulseMax, "Pulse (bpm)")
            ?? Range(v.Temperature, ConsultationRules.TempMin, ConsultationRules.TempMax, "Temperature (°F)")
            ?? Range(v.SpO2, ConsultationRules.SpO2Min, ConsultationRules.SpO2Max, "SpO2 (%)")
            ?? Range(v.Weight, ConsultationRules.WeightMin, ConsultationRules.WeightMax, "Weight (kg)")
            ?? Range(v.Height, ConsultationRules.HeightMin, ConsultationRules.HeightMax, "Height (cm)");
    }

    private static string? Range(decimal? value, decimal min, decimal max, string name)
    {
        return value is null || (value >= min && value <= max)
            ? null
            : $"{name} must be between {min:0.##} and {max:0.##}.";
    }

    // Turns database conflicts into a friendly message.
    private static async Task<ConsultationResult> SafeAsync(Func<Task<ConsultationResult>> action)
    {
        try
        {
            return await action();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ConsultationResult.Fail("This note was changed by someone else at the same time. Please reload and try again.");
        }
        catch (DbUpdateException)
        {
            return ConsultationResult.Fail("Could not save. Please try again.");
        }
    }
}
