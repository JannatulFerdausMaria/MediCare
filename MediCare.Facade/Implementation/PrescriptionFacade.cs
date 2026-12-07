using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Prescription engine (FR-31, FR-32).
/// Rules:
///  - A prescription belongs to one consultation. The doctor starts a Draft from the consultation screen.
///    Only one Draft per consultation at a time (consultation row is locked while making it).
///  - While Draft: add / remove medicines, advice, valid-until. Every change locks the prescription row first.
///  - Finalize: at least one medicine. Allergy / duplicate warnings must be confirmed by the doctor
///    ("Continue anyway"); the confirmed warnings are written to AuditLog. Then it is locked and can be printed.
///  - After finalize nothing is overwritten. "Revise" cancels the old one (reason in AuditLog, kept forever)
///    and makes a new Draft copy for the correction.
///  - Warnings (FR-32): drug allergy (from the "Drug Allergies" note of any consultation of the patient),
///    same medicine twice, two medicines of the same group, and the same medicine in another prescription
///    of the patient that is still valid.
/// </summary>
public class PrescriptionFacade : IPrescriptionFacade
{
    private readonly IPrescriptionRepository _repository;

    public PrescriptionFacade(IPrescriptionRepository repository)
    {
        _repository = repository;
    }

    // ---------------- Basic CRUD (kept from the generated facade) ----------------

    public Task<Prescription?> GetByIdAsync(long prescriptionId) => _repository.GetByIdAsync(prescriptionId);
    public Task<IEnumerable<Prescription>> GetAllAsync() => _repository.GetAllAsync();
    public Task AddAsync(Prescription entity) => _repository.AddAsync(entity);
    public Task UpdateAsync(Prescription entity) => _repository.UpdateAsync(entity);
    public Task DeleteAsync(long prescriptionId) => _repository.DeleteAsync(prescriptionId);

    // ---------------- Start ----------------

    public async Task<PrescriptionResult> StartAsync(long consultationId, string userId)
    {
        return await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var consultation = await _repository.LockConsultationAsync(consultationId);

            if (consultation is null)
            {
                return PrescriptionResult.Fail("Consultation not found.");
            }

            var draft = (await _repository.GetByConsultationAsync(consultationId))
                .FirstOrDefault(p => p.Status == PrescriptionStatus.Draft);

            if (draft is not null)
            {
                return PrescriptionResult.Ok(draft);
            }

            var made = await NewDraftAsync(consultation.ConsultationId, consultation.DoctorId, consultation.PatientId, null, null);
            return PrescriptionResult.Ok(made, $"Prescription {made.PrescriptionNo} started. Add the medicines, then Finalize.");
        }));
    }

    // ---------------- Read ----------------

    public async Task<PrescriptionDetails?> GetDetailsAsync(long prescriptionId)
    {
        var prescription = await _repository.GetDetailsAsync(prescriptionId);

        if (prescription is null)
        {
            return null;
        }

        var allergyNotes = await GetKnownAllergiesAsync(prescription.PatientId);
        var allergies = SplitAll(allergyNotes);
        var active = await _repository.GetActiveForPatientAsync(prescription.PatientId, DateTime.Today, prescription.PrescriptionId);

        var details = new PrescriptionDetails
        {
            Prescription = prescription,
            AllergyNotes = allergyNotes,
            Allergies = allergies,
            ActiveElsewhere = active,
            Warnings = CheckAll(prescription.PrescriptionItems.ToList(), allergies, active)
        };

        if (prescription.Status == PrescriptionStatus.Cancelled)
        {
            var audit = (await _repository.GetAuditsAsync(prescriptionId)).FirstOrDefault(a => a.Action == "PrescriptionCancelled");
            details.CancelReason = ReadReason(audit?.NewValues);
        }

        return details;
    }

    public Task<List<Prescription>> GetForConsultationAsync(long consultationId)
        => _repository.GetByConsultationAsync(consultationId);

    public Task<List<Prescription>> GetForPatientAsync(int patientId, bool finalizedOnly)
        => _repository.GetByPatientAsync(patientId, finalizedOnly);

    public Task<List<Prescription>> SearchAsync(DateTime? date, string? status, string? doctorUserId)
        => _repository.SearchAsync(date, status, doctorUserId);

    public async Task<List<KnownAllergy>> GetKnownAllergiesAsync(int patientId)
    {
        var notes = await _repository.GetPatientNotesAsync(patientId, ClinicalNoteType.Allergies);

        return notes
            .Where(n => !string.IsNullOrWhiteSpace(n.Content))
            .Select(n => new KnownAllergy
            {
                Text = n.Content.Trim(),
                RecordedAt = n.CreatedAt,
                ConsultationId = n.ConsultationId
            })
            .ToList();
    }

    // ---------------- Draft changes ----------------

    public async Task<PrescriptionResult> AddItemAsync(long prescriptionId, PrescriptionItemInput input, bool confirmWarnings)
    {
        var error = Clean(input);

        if (error is not null)
        {
            return PrescriptionResult.Fail(error);
        }

        return await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var prescription = await _repository.LockForUpdateAsync(prescriptionId);

            if (prescription is null)
            {
                return PrescriptionResult.Fail("Prescription not found.");
            }

            if (prescription.Status != PrescriptionStatus.Draft)
            {
                return PrescriptionResult.Fail("This prescription is already finalized. Use Revise to change it.");
            }

            if (prescription.PrescriptionItems.Count >= PrescriptionRules.MaxItems)
            {
                return PrescriptionResult.Fail($"A prescription can have at most {PrescriptionRules.MaxItems} medicines.");
            }

            var sameName = prescription.PrescriptionItems.FirstOrDefault(i =>
                Normalize(i.MedicineName) == Normalize(input.MedicineName) &&
                Normalize(i.Strength) == Normalize(input.Strength));

            if (sameName is not null)
            {
                return PrescriptionResult.Fail($"{input.MedicineName} is already in this prescription. Remove it first if you want to change it.");
            }

            var item = new PrescriptionItem
            {
                PrescriptionId = prescription.PrescriptionId,
                MedicineName = input.MedicineName,
                Strength = input.Strength,
                Dose = input.Dose,
                Frequency = input.Frequency,
                DurationDays = input.DurationDays,
                Quantity = input.Quantity!.Value,
                DispensedQuantity = 0,
                Instructions = input.Instructions
            };

            if (!confirmWarnings)
            {
                var allergies = SplitAll(await GetKnownAllergiesAsync(prescription.PatientId));
                var active = await _repository.GetActiveForPatientAsync(prescription.PatientId, DateTime.Today, prescription.PrescriptionId);
                var warnings = CheckItem(item, prescription.PrescriptionItems.ToList(), allergies, active);

                if (warnings.Count > 0)
                {
                    return PrescriptionResult.Confirm(warnings);
                }
            }

            _repository.Add(item);
            await _repository.SaveAsync();

            return PrescriptionResult.Ok(prescription, $"{item.MedicineName} added (quantity {item.Quantity:0.##}).");
        }));
    }

    public async Task<PrescriptionResult> RemoveItemAsync(long prescriptionId, long prescriptionItemId)
    {
        return await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var prescription = await _repository.LockForUpdateAsync(prescriptionId);

            if (prescription is null)
            {
                return PrescriptionResult.Fail("Prescription not found.");
            }

            if (prescription.Status != PrescriptionStatus.Draft)
            {
                return PrescriptionResult.Fail("This prescription is already finalized. Use Revise to change it.");
            }

            var item = prescription.PrescriptionItems.FirstOrDefault(i => i.PrescriptionItemId == prescriptionItemId);

            if (item is null)
            {
                return PrescriptionResult.Fail("This medicine was already removed.");
            }

            _repository.Remove(item);
            await _repository.SaveAsync();

            return PrescriptionResult.Ok(prescription, $"{item.MedicineName} removed.");
        }));
    }

    public async Task<PrescriptionResult> SaveNotesAsync(long prescriptionId, string? notes, DateTime? validUntil)
    {
        notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

        if (notes is { Length: > 1000 })
        {
            return PrescriptionResult.Fail("Advice can be at most 1000 characters.");
        }

        var validError = CheckValidUntil(validUntil);

        if (validError is not null)
        {
            return PrescriptionResult.Fail(validError);
        }

        return await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var prescription = await _repository.LockForUpdateAsync(prescriptionId);

            if (prescription is null)
            {
                return PrescriptionResult.Fail("Prescription not found.");
            }

            if (prescription.Status != PrescriptionStatus.Draft)
            {
                return PrescriptionResult.Fail("This prescription is already finalized. Use Revise to change it.");
            }

            prescription.Notes = notes;
            prescription.ValidUntil = validUntil?.Date;
            await _repository.SaveAsync();

            return PrescriptionResult.Ok(prescription, "Advice saved.");
        }));
    }

    // ---------------- Finalize ----------------

    public async Task<PrescriptionResult> FinalizeAsync(long prescriptionId, bool confirmWarnings, string userId, string? ipAddress)
    {
        return await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var prescription = await _repository.LockForUpdateAsync(prescriptionId);

            if (prescription is null)
            {
                return PrescriptionResult.Fail("Prescription not found.");
            }

            if (prescription.Status != PrescriptionStatus.Draft)
            {
                return PrescriptionResult.Fail("This prescription is already finalized.");
            }

            if (prescription.PrescriptionItems.Count == 0)
            {
                return PrescriptionResult.Fail("Add at least one medicine before finalizing.");
            }

            var validError = CheckValidUntil(prescription.ValidUntil);

            if (validError is not null)
            {
                return PrescriptionResult.Fail(validError);
            }

            var allergies = SplitAll(await GetKnownAllergiesAsync(prescription.PatientId));
            var active = await _repository.GetActiveForPatientAsync(prescription.PatientId, DateTime.Today, prescription.PrescriptionId);
            var warnings = CheckAll(prescription.PrescriptionItems.ToList(), allergies, active);

            if (warnings.Count > 0 && !confirmWarnings)
            {
                return PrescriptionResult.Confirm(warnings);
            }

            var now = DateTime.Now;

            prescription.Status = PrescriptionStatus.Finalized;
            prescription.IssuedAt = now;
            prescription.FinalizedAt = now;
            prescription.ValidUntil ??= now.Date.AddDays(PrescriptionRules.DefaultValidDays);

            _repository.Add(new AuditLog
            {
                UserId = userId,
                Action = warnings.Count > 0 ? "PrescriptionFinalizedWithWarnings" : "PrescriptionFinalized",
                EntityName = nameof(Prescription),
                EntityId = prescription.PrescriptionId.ToString(),
                NewValues = JsonSerializer.Serialize(new
                {
                    prescription.PrescriptionNo,
                    prescription.ConsultationId,
                    Items = prescription.PrescriptionItems.Count,
                    WarningsConfirmed = warnings
                }),
                IPAddress = Ip(ipAddress),
                CreatedAt = now
            });

            await _repository.SaveAsync();

            return PrescriptionResult.Ok(prescription,
                $"Prescription {prescription.PrescriptionNo} finalized. It is locked now and ready to print.");
        }));
    }

    // ---------------- Discard / Revise ----------------

    public async Task<PrescriptionResult> DiscardDraftAsync(long prescriptionId, string userId)
    {
        return await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var prescription = await _repository.LockForUpdateAsync(prescriptionId);

            if (prescription is null)
            {
                return PrescriptionResult.Fail("Prescription not found.");
            }

            if (prescription.Status != PrescriptionStatus.Draft)
            {
                return PrescriptionResult.Fail("Only a draft can be discarded. A finalized prescription is kept; use Revise.");
            }

            foreach (var item in prescription.PrescriptionItems.ToList())
            {
                _repository.Remove(item);
            }

            _repository.Remove(prescription);
            await _repository.SaveAsync();

            return PrescriptionResult.Ok(prescription, $"Draft {prescription.PrescriptionNo} discarded.");
        }));
    }

    public async Task<PrescriptionResult> ReviseAsync(long prescriptionId, string reason, string userId, string? ipAddress)
    {
        reason = reason?.Trim() ?? "";

        if (reason.Length < PrescriptionRules.MinReviseReasonLength || reason.Length > PrescriptionRules.MaxReviseReasonLength)
        {
            return PrescriptionResult.Fail(
                $"Reason is required ({PrescriptionRules.MinReviseReasonLength} to {PrescriptionRules.MaxReviseReasonLength} characters).");
        }

        return await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var prescription = await _repository.LockForUpdateAsync(prescriptionId);

            if (prescription is null)
            {
                return PrescriptionResult.Fail("Prescription not found.");
            }

            if (prescription.Status != PrescriptionStatus.Finalized)
            {
                return PrescriptionResult.Fail(prescription.Status == PrescriptionStatus.Cancelled
                    ? "This prescription was already revised by someone else. Nothing was changed."
                    : "Only a finalized prescription can be revised. Change the draft directly.");
            }

            // Same lock as "Write Prescription", so only one draft can exist for the consultation.
            await _repository.LockConsultationAsync(prescription.ConsultationId);

            var openDraft = (await _repository.GetByConsultationAsync(prescription.ConsultationId))
                .FirstOrDefault(p => p.Status == PrescriptionStatus.Draft);

            if (openDraft is not null)
            {
                return PrescriptionResult.Fail($"Draft {openDraft.PrescriptionNo} is already open for this consultation. Finish or discard it first.");
            }

            var now = DateTime.Now;
            prescription.Status = PrescriptionStatus.Cancelled;

            var copy = await NewDraftAsync(prescription.ConsultationId, prescription.DoctorId, prescription.PatientId,
                prescription.Notes, prescription.PrescriptionItems);

            _repository.Add(new AuditLog
            {
                UserId = userId,
                Action = "PrescriptionCancelled",
                EntityName = nameof(Prescription),
                EntityId = prescription.PrescriptionId.ToString(),
                OldValues = JsonSerializer.Serialize(new { Status = PrescriptionStatus.Finalized, prescription.PrescriptionNo }),
                NewValues = JsonSerializer.Serialize(new
                {
                    Status = PrescriptionStatus.Cancelled,
                    Reason = reason,
                    ReplacedById = copy.PrescriptionId,
                    ReplacedByNo = copy.PrescriptionNo
                }),
                IPAddress = Ip(ipAddress),
                CreatedAt = now
            });

            await _repository.SaveAsync();

            return PrescriptionResult.Ok(copy,
                $"{prescription.PrescriptionNo} cancelled (kept in history). New draft {copy.PrescriptionNo} has the same medicines: correct it and Finalize.");
        }));
    }

    // ---------------- Warnings (FR-32) ----------------

    // Warnings for one new medicine against the other medicines, allergies and other valid prescriptions.
    private static List<string> CheckItem(PrescriptionItem item, List<PrescriptionItem> others, List<string> allergies, List<Prescription> active)
    {
        var warnings = new List<string>();
        var name = Display(item);
        var generics = MedicineSafety.Generics(item.MedicineName);
        var groups = MedicineSafety.GroupsOf(generics);

        foreach (var allergy in allergies)
        {
            var why = MedicineSafety.AllergyReason(item.MedicineName, allergy);

            if (why is not null)
            {
                warnings.Add($"ALLERGY: {name} - patient is allergic to \"{allergy}\" ({why}).");
            }
        }

        foreach (var other in others)
        {
            var otherGenerics = MedicineSafety.Generics(other.MedicineName);
            var same = generics.Intersect(otherGenerics).FirstOrDefault();

            if (same is not null)
            {
                warnings.Add($"DUPLICATE: {name} and {Display(other)} are the same medicine ({same}).");
                continue;
            }

            var group = groups.Intersect(MedicineSafety.GroupsOf(otherGenerics)).FirstOrDefault();

            if (group is not null)
            {
                warnings.Add($"SAME GROUP: {name} and {Display(other)} are both {group} medicines.");
            }
        }

        foreach (var rx in active)
        {
            foreach (var other in rx.PrescriptionItems)
            {
                var same = generics.Intersect(MedicineSafety.Generics(other.MedicineName)).FirstOrDefault();

                if (same is not null)
                {
                    var until = rx.ValidUntil.HasValue ? $", valid until {rx.ValidUntil.Value:dd MMM yyyy}" : "";
                    warnings.Add($"ALREADY PRESCRIBED: {name} - patient already has {Display(other)} in {rx.PrescriptionNo}{until}.");
                }
            }
        }

        return warnings;
    }

    // Warnings for the whole prescription (screen + finalize). Each pair is checked once.
    private static List<string> CheckAll(List<PrescriptionItem> items, List<string> allergies, List<Prescription> active)
    {
        var warnings = new List<string>();

        for (var i = 0; i < items.Count; i++)
        {
            warnings.AddRange(CheckItem(items[i], items.Take(i).ToList(), allergies, active));
        }

        return warnings.Distinct().ToList();
    }

    private static List<string> SplitAll(List<KnownAllergy> notes)
    {
        return notes
            .SelectMany(n => MedicineSafety.SplitAllergies(n.Text))
            .GroupBy(a => a.ToLowerInvariant())
            .Select(g => g.First())
            .ToList();
    }

    // ---------------- Helpers ----------------

    private async Task<Prescription> NewDraftAsync(long consultationId, int doctorId, int patientId, string? notes,
                                                   IEnumerable<PrescriptionItem>? copyItems)
    {
        var now = DateTime.Now;

        var prescription = new Prescription
        {
            ConsultationId = consultationId,
            DoctorId = doctorId,
            PatientId = patientId,
            PrescriptionNo = "TMP-" + Guid.NewGuid().ToString("N"),   // unique placeholder, replaced below
            Status = PrescriptionStatus.Draft,
            Notes = notes,
            IssuedAt = now
        };

        _repository.Add(prescription);
        await _repository.SaveAsync();   // gives the id

        prescription.PrescriptionNo = $"{PrescriptionRules.NumberPrefix}{now:yyyyMMdd}-{prescription.PrescriptionId:D6}";

        foreach (var old in copyItems ?? Enumerable.Empty<PrescriptionItem>())
        {
            _repository.Add(new PrescriptionItem
            {
                PrescriptionId = prescription.PrescriptionId,
                MedicineName = old.MedicineName,
                Strength = old.Strength,
                Dose = old.Dose,
                Frequency = old.Frequency,
                DurationDays = old.DurationDays,
                Quantity = old.Quantity,
                DispensedQuantity = 0,
                Instructions = old.Instructions
            });
        }

        await _repository.SaveAsync();
        return prescription;
    }

    // Trims the input, fills the quantity, and returns an error message (or null when OK).
    private static string? Clean(PrescriptionItemInput input)
    {
        input.MedicineName = input.MedicineName?.Trim() ?? "";
        input.Strength = string.IsNullOrWhiteSpace(input.Strength) ? null : input.Strength.Trim();
        input.Dose = input.Dose?.Trim() ?? "";
        input.Frequency = input.Frequency?.Trim() ?? "";
        input.Instructions = string.IsNullOrWhiteSpace(input.Instructions) ? null : input.Instructions.Trim();

        if (input.MedicineName.Length == 0) return "Write the medicine name.";
        if (input.MedicineName.Length > 200) return "Medicine name can be at most 200 characters.";
        if (input.Strength is { Length: > 100 }) return "Strength can be at most 100 characters.";
        if (input.Dose.Length == 0) return "Write the dose (for example 1 tablet or 5 ml).";
        if (input.Dose.Length > 100) return "Dose can be at most 100 characters.";
        if (input.Frequency.Length == 0) return "Write how often (for example 1+0+1).";
        if (input.Frequency.Length > 100) return "Frequency can be at most 100 characters.";
        if (input.Instructions is { Length: > 500 }) return "Instructions can be at most 500 characters.";

        if (input.DurationDays < PrescriptionRules.MinDurationDays || input.DurationDays > PrescriptionRules.MaxDurationDays)
        {
            return $"Duration must be {PrescriptionRules.MinDurationDays} to {PrescriptionRules.MaxDurationDays} days.";
        }

        input.Quantity ??= PrescriptionRules.AutoQuantity(input.Dose, input.Frequency, input.DurationDays);

        if (input.Quantity is null)
        {
            return "Write the total quantity (for example 1 bottle = 1). It is calculated by itself only for tablets / capsules with a frequency like 1+0+1.";
        }

        if (input.Quantity <= 0 || input.Quantity > PrescriptionRules.MaxQuantity)
        {
            return $"Quantity must be more than 0 and at most {PrescriptionRules.MaxQuantity:0}.";
        }

        input.Quantity = Math.Round(input.Quantity.Value, 2);
        return null;
    }

    private static string? CheckValidUntil(DateTime? validUntil)
    {
        if (!validUntil.HasValue) return null;

        if (validUntil.Value.Date < DateTime.Today)
        {
            return "Valid until cannot be in the past.";
        }

        if (validUntil.Value.Date > DateTime.Today.AddDays(PrescriptionRules.MaxValidDays))
        {
            return $"Valid until can be at most {PrescriptionRules.MaxValidDays} days from today.";
        }

        return null;
    }

    private static string Display(PrescriptionItem item)
        => string.IsNullOrWhiteSpace(item.Strength) ? item.MedicineName : $"{item.MedicineName} {item.Strength}";

    private static string Normalize(string? text)
        => string.Join(' ', (text ?? "").ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private static string? Ip(string? ipAddress) => ipAddress is { Length: > 45 } ? ipAddress[..45] : ipAddress;

    private static string? ReadReason(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;

        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.TryGetProperty("Reason", out var r) ? r.GetString() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // Turns database conflicts into a friendly message.
    private static async Task<PrescriptionResult> SafeAsync(Func<Task<PrescriptionResult>> action)
    {
        try
        {
            return await action();
        }
        catch (DbUpdateConcurrencyException)
        {
            return PrescriptionResult.Fail("This prescription was changed by someone else at the same time. Please reload and try again.");
        }
        catch (DbUpdateException)
        {
            return PrescriptionResult.Fail("Could not save. Please try again.");
        }
    }
}
