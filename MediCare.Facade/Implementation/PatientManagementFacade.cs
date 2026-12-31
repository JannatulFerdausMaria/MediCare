using MediCare.DataAccess.Interface;
using MediCare.DataAccess.Models;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Patient Management (Task 23). See IPatientManagementFacade.
/// </summary>
public class PatientManagementFacade : IPatientManagementFacade
{
    // A bucket bigger than this (for example a test phone number used by 300 patients) is cut,
    // so the scan never builds millions of pairs.
    private const int MaxBucketSize = 25;

    private readonly IPatientManagementRepository _repository;

    public PatientManagementFacade(IPatientManagementRepository repository)
    {
        _repository = repository;
    }

    // ------------------------------------------------------------------ search / profile

    public async Task<PatientListModel> SearchAsync(PatientFilter? filter)
    {
        filter ??= new PatientFilter();

        bool? active = filter.Status switch
        {
            "active" => true,
            "inactive" => false,
            _ => null
        };

        return new PatientListModel
        {
            Filter = filter,
            Patients = await _repository.SearchAsync(filter.Q, active, PatientRules.MaxListRows)
        };
    }

    public Task<Patient?> GetAsync(int patientId) => _repository.GetAsync(patientId);

    public Task<Patient?> GetByNoAsync(string patientNo) => _repository.GetByNoAsync(patientNo);

    public async Task<PatientProfile?> GetProfileAsync(int patientId, BranchScope scope)
    {
        var patient = await _repository.GetAsync(patientId);
        if (patient is null) return null;

        var profile = new PatientProfile
        {
            Patient = patient,
            Counts = await _repository.CountLinksAsync(patientId),
            RecentVisits = await _repository.GetRecentVisitsAsync(patientId, scope.Branches, PatientRules.RecentAppointments),
            BranchText = scope.BranchText
        };

        if (patient.IsActive)
        {
            profile.PossibleDuplicates = await FindMatchesAsync(ToInput(patient), patient.PatientId);
        }
        else
        {
            var keptId = await _repository.GetMergedIntoAsync(patientId);
            if (keptId.HasValue) profile.MergedInto = await _repository.GetAsync(keptId.Value);
        }

        return profile;
    }

    // ------------------------------------------------------------------ duplicates

    public async Task<List<DuplicateMatch>> FindMatchesAsync(PatientDetailsInput input, int? excludePatientId)
    {
        var candidates = await _repository.FindCandidatesAsync(
            PatientMatcher.PhoneTail(input.Phone), input.Email, input.FullName, excludePatientId);

        var me = new PatientMatchRow
        {
            PatientId = excludePatientId ?? 0,
            FullName = input.FullName,
            Phone = input.Phone,
            Email = input.Email,
            DateOfBirth = input.DateOfBirth,
            Gender = input.Gender
        };

        var matches = new List<DuplicateMatch>();
        foreach (var candidate in candidates)
        {
            var result = PatientMatcher.Compare(me, candidate);
            if (result is null) continue;

            matches.Add(new DuplicateMatch
            {
                Patient = candidate,
                Level = result.Value.Level,
                Reasons = result.Value.Reasons
            });
        }

        return matches
            .OrderByDescending(m => m.IsStrong)
            .ThenBy(m => m.Patient.CreatedAt)
            .ToList();
    }

    public async Task<DuplicateListModel> FindDuplicatePairsAsync(string? level)
    {
        var rows = await _repository.GetActiveMatchRowsAsync();

        // Only records in the same bucket can match (Compare needs one of these to be equal).
        var buckets = new List<List<PatientMatchRow>>();
        buckets.AddRange(Buckets(rows, r => PatientMatcher.NormalizePhone(r.Phone), minLength: 6));
        buckets.AddRange(Buckets(rows, r => PatientMatcher.NormalizeEmail(r.Email), minLength: 3));
        buckets.AddRange(Buckets(rows,
            r => r.DateOfBirth.HasValue ? PatientMatcher.NormalizeName(r.FullName) + "|" + r.DateOfBirth.Value.ToString("yyyyMMdd") : "",
            minLength: 3));

        var seen = new HashSet<(int, int)>();
        var pairs = new List<DuplicatePair>();

        foreach (var bucket in buckets)
        {
            var items = bucket.OrderBy(r => r.CreatedAt).ThenBy(r => r.PatientId).Take(MaxBucketSize).ToList();

            for (var i = 0; i < items.Count; i++)
            {
                for (var j = i + 1; j < items.Count; j++)
                {
                    var key = (Math.Min(items[i].PatientId, items[j].PatientId), Math.Max(items[i].PatientId, items[j].PatientId));
                    if (!seen.Add(key)) continue;

                    var result = PatientMatcher.Compare(items[i], items[j]);
                    if (result is null) continue;

                    pairs.Add(new DuplicatePair
                    {
                        First = items[i],     // older record first
                        Second = items[j],
                        Level = result.Value.Level,
                        Reasons = result.Value.Reasons
                    });
                }
            }
        }

        var model = new DuplicateListModel
        {
            PatientsScanned = rows.Count,
            StrongCount = pairs.Count(p => p.IsStrong),
            PossibleCount = pairs.Count(p => !p.IsStrong),
            Level = level == DuplicateLevel.Strong || level == DuplicateLevel.Possible ? level : null
        };

        var shown = pairs
            .Where(p => model.Level == null || p.Level == model.Level)
            .OrderByDescending(p => p.IsStrong)
            .ThenByDescending(p => p.Second.CreatedAt)
            .ToList();

        model.IsCut = shown.Count > PatientRules.MaxDuplicatePairs;
        model.Pairs = shown.Take(PatientRules.MaxDuplicatePairs).ToList();
        return model;
    }

    private static IEnumerable<List<PatientMatchRow>> Buckets(List<PatientMatchRow> rows, Func<PatientMatchRow, string> key,
                                                              int minLength)
    {
        return rows
            .Select(r => (Key: key(r), Row: r))
            .Where(x => x.Key.Length >= minLength)
            .GroupBy(x => x.Key)
            .Where(g => g.Count() > 1)
            .Select(g => g.Select(x => x.Row).ToList());
    }

    // ------------------------------------------------------------------ register / edit

    public string? Validate(PatientDetailsInput input)
    {
        if (string.IsNullOrWhiteSpace(input.FullName)) return "Full name is required.";
        if (string.IsNullOrWhiteSpace(input.Phone)) return "Phone is required.";
        if (PatientMatcher.NormalizePhone(input.Phone).Length < 6) return "Enter a valid phone number.";
        if (!PatientRules.Genders.Contains(input.Gender)) return "Please select gender.";

        if (!string.IsNullOrWhiteSpace(input.BloodGroup) && !PatientRules.BloodGroups.Contains(input.BloodGroup))
            return "Select a blood group from the list.";

        if (input.DateOfBirth.HasValue)
        {
            if (input.DateOfBirth.Value.Date > DateTime.Today) return "Date of birth cannot be in the future.";
            if (input.DateOfBirth.Value.Year < 1900) return "Date of birth is too old.";
        }

        return null;
    }

    public async Task<PatientSaveResult> RegisterAsync(PatientDetailsInput input)
    {
        var error = Validate(input);
        if (error != null) return PatientSaveResult.Fail(error);

        var patient = new Patient
        {
            // Same format as online registration (AccountController.Register) and walk-in registration.
            PatientNo = "PAT" + Guid.NewGuid().ToString("N")[..12].ToUpper(),
            UserId = null,   // registered by staff: no login account
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Apply(patient, input);

        await _repository.AddAsync(patient);
        return new PatientSaveResult { Success = true, Patient = patient };
    }

    public async Task<PatientSaveResult> UpdateAsync(int patientId, PatientDetailsInput input, byte[] rowVersion)
    {
        var error = Validate(input);
        if (error != null) return PatientSaveResult.Fail(error);

        var patient = await _repository.GetAsync(patientId);
        if (patient is null) return PatientSaveResult.Fail("Patient not found.");
        if (!patient.IsActive) return PatientSaveResult.Fail("This patient record is inactive. Activate it first.");

        var before = ToInput(patient);
        Apply(patient, input);
        var changes = Diff(before, ToInput(patient));

        if (changes.Count == 0)
            return new PatientSaveResult { Success = true, Patient = patient };

        patient.UpdatedAt = DateTime.UtcNow;

        if (!await _repository.SaveAsync(patient, rowVersion))
            return PatientSaveResult.Fail("Someone else changed this patient while you were editing. Open the page again and redo your change.");

        return new PatientSaveResult { Success = true, Patient = patient, Changes = changes };
    }

    public async Task<PatientSaveResult> SetActiveAsync(int patientId, bool active, byte[] rowVersion)
    {
        var patient = await _repository.GetAsync(patientId);
        if (patient is null) return PatientSaveResult.Fail("Patient not found.");
        if (patient.IsActive == active) return new PatientSaveResult { Success = true, Patient = patient };

        if (active)
        {
            // A merged record stays inactive: its visits, bills etc. now belong to the kept record.
            var keptId = await _repository.GetMergedIntoAsync(patientId);
            if (keptId.HasValue)
                return PatientSaveResult.Fail("This record was merged into another patient and cannot be activated again.");
        }

        patient.IsActive = active;
        patient.UpdatedAt = DateTime.UtcNow;

        if (!await _repository.SaveAsync(patient, rowVersion))
            return PatientSaveResult.Fail("Someone else changed this patient. Open the page again.");

        return new PatientSaveResult { Success = true, Patient = patient };
    }

    // ------------------------------------------------------------------ merge

    public async Task<MergePreview?> GetMergePreviewAsync(int keepPatientId, int duplicatePatientId)
    {
        var keep = await _repository.GetAsync(keepPatientId);
        var duplicate = await _repository.GetAsync(duplicatePatientId);
        if (keep is null || duplicate is null) return null;

        var preview = new MergePreview
        {
            Keep = keep,
            Duplicate = duplicate,
            KeepCounts = await _repository.CountLinksAsync(keep.PatientId),
            DuplicateCounts = await _repository.CountLinksAsync(duplicate.PatientId),
            FieldsToFill = FieldsToFill(keep, duplicate),
            MovesLogin = keep.UserId == null && duplicate.UserId != null,
            BothHaveLogin = keep.UserId != null && duplicate.UserId != null
        };

        var match = PatientMatcher.Compare(ToMatchRow(keep), ToMatchRow(duplicate));
        if (match.HasValue)
        {
            preview.Level = match.Value.Level;
            preview.Reasons = match.Value.Reasons;
        }

        preview.Error = CheckMerge(keep, duplicate);
        return preview;
    }

    public async Task<MergeResult> MergeAsync(int keepPatientId, int duplicatePatientId, byte[] keepRowVersion,
                                              byte[] duplicateRowVersion)
    {
        var keep = await _repository.GetAsync(keepPatientId);
        var duplicate = await _repository.GetAsync(duplicatePatientId);
        if (keep is null || duplicate is null) return MergeResult.Fail("Patient not found.");

        var error = CheckMerge(keep, duplicate);
        if (error != null) return MergeResult.Fail(error);

        var fills = FieldsToFill(keep, duplicate);
        FillEmptyFields(keep, duplicate);

        var moveLogin = keep.UserId == null && duplicate.UserId != null;

        var moved = await _repository.MergeAsync(keep, keepRowVersion, duplicate, duplicateRowVersion, moveLogin);
        if (moved is null)
            return MergeResult.Fail("One of the two records was changed by someone else after you opened this page. Check them again.");

        return new MergeResult
        {
            Success = true,
            Moved = moved,
            FilledFields = fills,
            MovedLogin = moveLogin,
            KeepNo = keep.PatientNo,
            DuplicateNo = duplicate.PatientNo
        };
    }

    private static string? CheckMerge(Patient keep, Patient duplicate)
    {
        if (keep.PatientId == duplicate.PatientId) return "Choose two different patient records.";
        if (!keep.IsActive) return $"{keep.PatientNo} is inactive. The record you keep must be active.";
        if (!duplicate.IsActive) return $"{duplicate.PatientNo} is already inactive (maybe already merged).";
        return null;
    }

    // Only empty fields of the kept record are filled. Name, phone and gender always stay as they are.
    private static List<MergeFieldFill> FieldsToFill(Patient keep, Patient duplicate)
    {
        var list = new List<MergeFieldFill>();

        void Check(string field, string? keepValue, string? dupValue)
        {
            if (string.IsNullOrWhiteSpace(keepValue) && !string.IsNullOrWhiteSpace(dupValue))
                list.Add(new MergeFieldFill { Field = field, Value = dupValue });
        }

        Check("Email", keep.Email, duplicate.Email);
        Check("Date of birth", keep.DateOfBirth?.ToString("dd MMM yyyy"), duplicate.DateOfBirth?.ToString("dd MMM yyyy"));
        Check("Blood group", keep.BloodGroup, duplicate.BloodGroup);
        Check("Address", keep.Address, duplicate.Address);
        Check("City", keep.City, duplicate.City);
        Check("Guardian name", keep.GuardianName, duplicate.GuardianName);
        Check("Guardian phone", keep.GuardianPhone, duplicate.GuardianPhone);
        Check("Emergency contact", keep.EmergencyContact, duplicate.EmergencyContact);

        return list;
    }

    private static void FillEmptyFields(Patient keep, Patient duplicate)
    {
        static string? Pick(string? keepValue, string? dupValue) =>
            string.IsNullOrWhiteSpace(keepValue) && !string.IsNullOrWhiteSpace(dupValue) ? dupValue : keepValue;

        keep.Email = Pick(keep.Email, duplicate.Email);
        keep.DateOfBirth ??= duplicate.DateOfBirth;
        keep.BloodGroup = Pick(keep.BloodGroup, duplicate.BloodGroup);
        keep.Address = Pick(keep.Address, duplicate.Address);
        keep.City = Pick(keep.City, duplicate.City);
        keep.GuardianName = Pick(keep.GuardianName, duplicate.GuardianName);
        keep.GuardianPhone = Pick(keep.GuardianPhone, duplicate.GuardianPhone);
        keep.EmergencyContact = Pick(keep.EmergencyContact, duplicate.EmergencyContact);
    }

    // ------------------------------------------------------------------ helpers

    private static void Apply(Patient patient, PatientDetailsInput input)
    {
        patient.FullName = input.FullName.Trim();
        patient.Phone = input.Phone.Trim();
        patient.Gender = input.Gender;
        patient.DateOfBirth = input.DateOfBirth?.Date;
        patient.Email = Clean(input.Email);
        patient.BloodGroup = Clean(input.BloodGroup);
        patient.Address = Clean(input.Address);
        patient.City = Clean(input.City);
        patient.GuardianName = Clean(input.GuardianName);
        patient.GuardianPhone = Clean(input.GuardianPhone);
        patient.EmergencyContact = Clean(input.EmergencyContact);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static PatientDetailsInput ToInput(Patient p) => new()
    {
        FullName = p.FullName,
        Phone = p.Phone,
        Gender = p.Gender,
        DateOfBirth = p.DateOfBirth,
        Email = p.Email,
        BloodGroup = p.BloodGroup,
        Address = p.Address,
        City = p.City,
        GuardianName = p.GuardianName,
        GuardianPhone = p.GuardianPhone,
        EmergencyContact = p.EmergencyContact
    };

    private static PatientMatchRow ToMatchRow(Patient p) => new()
    {
        PatientId = p.PatientId,
        PatientNo = p.PatientNo,
        FullName = p.FullName,
        Phone = p.Phone,
        Email = p.Email,
        DateOfBirth = p.DateOfBirth,
        Gender = p.Gender,
        HasLogin = p.UserId != null,
        CreatedAt = p.CreatedAt
    };

    // Field name -> old value, for the fields that changed.
    private static Dictionary<string, string?> Diff(PatientDetailsInput before, PatientDetailsInput after)
    {
        var changes = new Dictionary<string, string?>();

        void Check(string name, string? oldValue, string? newValue)
        {
            if (!string.Equals(oldValue ?? "", newValue ?? "", StringComparison.Ordinal)) changes[name] = oldValue;
        }

        Check(nameof(before.FullName), before.FullName, after.FullName);
        Check(nameof(before.Phone), before.Phone, after.Phone);
        Check(nameof(before.Gender), before.Gender, after.Gender);
        Check(nameof(before.DateOfBirth), before.DateOfBirth?.ToString("yyyy-MM-dd"), after.DateOfBirth?.ToString("yyyy-MM-dd"));
        Check(nameof(before.Email), before.Email, after.Email);
        Check(nameof(before.BloodGroup), before.BloodGroup, after.BloodGroup);
        Check(nameof(before.Address), before.Address, after.Address);
        Check(nameof(before.City), before.City, after.City);
        Check(nameof(before.GuardianName), before.GuardianName, after.GuardianName);
        Check(nameof(before.GuardianPhone), before.GuardianPhone, after.GuardianPhone);
        Check(nameof(before.EmergencyContact), before.EmergencyContact, after.EmergencyContact);

        return changes;
    }
}
