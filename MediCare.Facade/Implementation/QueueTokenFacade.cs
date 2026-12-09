using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Queue &amp; Token engine (FR-23).
/// Rules:
///  - Token numbers start at 1 every day, separately for each doctor assignment
///    (doctor + branch + department). Unique index: (DoctorBranchDepartmentId, TokenDate, TokenNumber).
///  - A token is given when a Confirmed appointment of today is checked in at reception,
///    or directly to a walk-in patient (AppointmentId = null).
///  - Every change locks that doctor's queue for the day, so numbers never repeat
///    and two people cannot call the same patient.
///  - Only one patient per doctor is "Called" at a time.
///  - Urgent tokens are called before Normal ones; otherwise lowest number first.
/// </summary>
public class QueueTokenFacade : IQueueTokenFacade
{
    private readonly IQueueTokenRepository _repository;
    private readonly IAppointmentRepository _appointmentRepository;
    private readonly IPatientRepository _patientRepository;
    private readonly IDoctorBranchDepartmentRepository _assignmentRepository;
    private readonly IDoctorRepository _doctorRepository;
    private readonly ISystemSettingFacade _settings;
    private readonly IDoctorScheduleFacade _scheduleFacade;

    public QueueTokenFacade(
        IQueueTokenRepository repository,
        IAppointmentRepository appointmentRepository,
        IPatientRepository patientRepository,
        IDoctorBranchDepartmentRepository assignmentRepository,
        IDoctorRepository doctorRepository,
        IDoctorScheduleFacade scheduleFacade,
        ISystemSettingFacade settings)
    {
        _repository = repository;
        _appointmentRepository = appointmentRepository;
        _patientRepository = patientRepository;
        _assignmentRepository = assignmentRepository;
        _doctorRepository = doctorRepository;
        _scheduleFacade = scheduleFacade;
        _settings = settings;
    }

    // ---------------- Basic CRUD (kept from the generated facade) ----------------

    public Task<QueueToken?> GetByIdAsync(long queueTokenId) => _repository.GetByIdAsync(queueTokenId);
    public Task<IEnumerable<QueueToken>> GetAllAsync() => _repository.GetAllAsync();
    public Task AddAsync(QueueToken entity) => _repository.AddAsync(entity);
    public Task UpdateAsync(QueueToken entity) => _repository.UpdateAsync(entity);
    public Task DeleteAsync(long queueTokenId) => _repository.DeleteAsync(queueTokenId);

    // ---------------- Reception ----------------

    public async Task<List<CheckInRow>> GetCheckInListAsync(DateTime date, int? doctorBranchDepartmentId)
    {
        var appointments = (await _appointmentRepository.SearchAsync(null, date.Date, null, doctorBranchDepartmentId))
            // Walk-in visit records (Task 8) already have their token; they are not booked appointments.
            .Where(a => a.AppointmentType != AppointmentTypes.WalkIn)
            .Where(a => a.Status == AppointmentStatus.Pending ||
                        a.Status == AppointmentStatus.Confirmed ||
                        a.Status == AppointmentStatus.Completed)
            .OrderBy(a => a.ScheduleSlot.StartTime)
            .ThenBy(a => a.Patient.FullName)
            .ToList();

        var tokens = await _repository.GetActiveForAppointmentsAsync(appointments.Select(a => a.AppointmentId));

        return appointments
            .Select(a => new CheckInRow
            {
                Appointment = a,
                Token = tokens.TryGetValue(a.AppointmentId, out var t) ? t : null
            })
            .ToList();
    }

    public Task<List<QueueToken>> GetWalkInsAsync(DateTime date, int? doctorBranchDepartmentId)
        => _repository.GetWalkInsAsync(date.Date, doctorBranchDepartmentId);

    public async Task<QueueResult> CheckInAsync(long appointmentId, string priority, string? userId)
    {
        var appointment = await _appointmentRepository.GetDetailsAsync(appointmentId);

        if (appointment is null)
        {
            return QueueResult.Fail("Appointment not found.");
        }

        if (appointment.Status == AppointmentStatus.Pending)
        {
            return QueueResult.Fail("This booking is not confirmed yet. Confirm it first, then check in.");
        }

        if (appointment.Status != AppointmentStatus.Confirmed)
        {
            return QueueResult.Fail($"A {appointment.Status} appointment cannot be checked in.");
        }

        var today = DateTime.Today;
        var slot = appointment.ScheduleSlot;

        if (slot.SlotDate.Date != today)
        {
            return QueueResult.Fail($"This appointment is for {slot.SlotDate:dd MMM yyyy}. Only today's appointments can be checked in.");
        }

        var assignment = slot.DoctorBranchDepartment;

        if (assignment is null || !assignment.IsActive || !(assignment.Doctor?.IsActive ?? false))
        {
            return QueueResult.Fail("This doctor is not active any more. Please reschedule the appointment.");
        }

        priority = ValidPriority(priority);

        return await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var now = DateTime.Now;
            var queue = await _repository.LockQueueAsync(slot.DoctorBranchDepartmentId, today);

            var existing = queue.FirstOrDefault(t => t.AppointmentId == appointmentId && t.Status != QueueStatus.Cancelled);

            if (existing is not null)
            {
                return QueueResult.Fail($"Already checked in. Token #{existing.TokenNumber} ({existing.Status}).");
            }

            var token = NewToken(queue, slot.DoctorBranchDepartmentId, appointment.PatientId, appointmentId, priority, today, now);
            _repository.Add(token);

            // Write the check-in to the appointment's history (status stays Confirmed).
            var tracked = await _appointmentRepository.GetForUpdateAsync(appointmentId);

            if (tracked is not null)
            {
                AddHistory(tracked, tracked.Status, tracked.Status, userId, now,
                    $"Checked in at reception. Token #{token.TokenNumber}" +
                    (priority == QueuePriority.Urgent ? " (Urgent)" : ""));
            }

            await _repository.SaveAsync();
            return QueueResult.Ok(token);
        }));
    }

    public async Task<QueueResult> IssueWalkInTokenAsync(int patientId, int doctorBranchDepartmentId, string priority, string? userId)
    {
        var patient = await _patientRepository.GetByIdAsync(patientId);

        if (patient is null || !patient.IsActive)
        {
            return QueueResult.Fail("Patient not found or inactive.");
        }

        var assignment = await _assignmentRepository.GetByIdAsync(doctorBranchDepartmentId);
        var doctor = assignment is null ? null : await _doctorRepository.GetByIdAsync(assignment.DoctorId);

        if (assignment is null || !assignment.IsActive || doctor is null || !doctor.IsActive)
        {
            return QueueResult.Fail("Please choose an active doctor.");
        }

        var today = DateTime.Today;

        // The doctor must be working today (weekly schedule, minus holidays and leave).
        var todaySlots = await _scheduleFacade.GetSlotPreviewAsync(doctorBranchDepartmentId, today, 1);

        if (todaySlots.Count == 0)
        {
            return QueueResult.Fail($"{doctor.FullName} has no schedule today.");
        }

        if (todaySlots.All(s => s.IsBlocked))
        {
            return QueueResult.Fail($"{doctor.FullName} is not available today. {todaySlots[0].BlockReason}".Trim());
        }

        priority = ValidPriority(priority);

        return await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var now = DateTime.Now;
            var queue = await _repository.LockQueueAsync(doctorBranchDepartmentId, today);

            var open = queue.FirstOrDefault(t => t.PatientId == patientId && QueueStatus.Open.Contains(t.Status));

            if (open is not null)
            {
                return QueueResult.Fail($"{patient.FullName} is already in this doctor's queue today. Token #{open.TokenNumber} ({open.Status}).");
            }

            var token = NewToken(queue, doctorBranchDepartmentId, patientId, null, priority, today, now);
            _repository.Add(token);

            await _repository.SaveAsync();
            return QueueResult.Ok(token);
        }));
    }

    public Task<QueueToken?> GetDetailsAsync(long queueTokenId) => _repository.GetDetailsAsync(queueTokenId);

    public async Task<int> GetPositionAsync(QueueToken token)
    {
        if (token.Status != QueueStatus.Waiting)
        {
            return 0;
        }

        var queue = await _repository.GetQueueAsync(token.DoctorBranchDepartmentId, token.TokenDate);
        var order = CallingOrder(queue.Where(t => t.Status == QueueStatus.Waiting))
            .Select(t => t.QueueTokenId)
            .ToList();

        var index = order.IndexOf(token.QueueTokenId);
        return index < 0 ? 0 : index;
    }

    public Task<QueueResult> CancelAsync(long queueTokenId, string? userId)
    {
        return ChangeAsync(queueTokenId, (queue, token, now) =>
        {
            if (token.Status != QueueStatus.Waiting && token.Status != QueueStatus.Skipped)
            {
                return $"Only a Waiting or Skipped token can be cancelled. Token #{token.TokenNumber} is {token.Status}.";
            }

            token.Status = QueueStatus.Cancelled;
            return null;
        });
    }

    // ---------------- Doctor / Nurse ----------------

    public async Task<QueueBoard> GetBoardAsync(int doctorBranchDepartmentId, DateTime date)
    {
        var tokens = await _repository.GetQueueAsync(doctorBranchDepartmentId, date.Date);

        return new QueueBoard
        {
            DoctorBranchDepartmentId = doctorBranchDepartmentId,
            Date = date.Date,
            Current = tokens.Where(t => t.Status == QueueStatus.Called)
                            .OrderByDescending(t => t.CalledAt)
                            .FirstOrDefault(),
            Waiting = CallingOrder(tokens.Where(t => t.Status == QueueStatus.Waiting)).ToList(),
            Skipped = tokens.Where(t => t.Status == QueueStatus.Skipped).OrderBy(t => t.TokenNumber).ToList(),
            Completed = tokens.Where(t => t.Status == QueueStatus.Completed).OrderByDescending(t => t.CompletedAt).ToList(),
            Cancelled = tokens.Where(t => t.Status == QueueStatus.Cancelled).OrderBy(t => t.TokenNumber).ToList()
        };
    }

    public async Task<QueueResult> CallNextAsync(int doctorBranchDepartmentId, string? userId)
    {
        var today = DateTime.Today;

        return await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var now = DateTime.Now;
            var queue = await _repository.LockQueueAsync(doctorBranchDepartmentId, today);

            var busy = BusyError(queue, null);

            if (busy is not null)
            {
                return QueueResult.Fail(busy);
            }

            var next = CallingOrder(queue.Where(t => t.Status == QueueStatus.Waiting)).FirstOrDefault();

            if (next is null)
            {
                return QueueResult.Fail("Nobody is waiting.");
            }

            next.Status = QueueStatus.Called;
            next.CalledAt = now;

            await _repository.SaveAsync();
            return QueueResult.Ok(next);
        }));
    }

    public Task<QueueResult> CallAsync(long queueTokenId, string? userId)
    {
        return ChangeAsync(queueTokenId, (queue, token, now) =>
        {
            if (token.Status != QueueStatus.Waiting)
            {
                return $"Token #{token.TokenNumber} is {token.Status}, not Waiting.";
            }

            var busy = BusyError(queue, token);

            if (busy is not null)
            {
                return busy;
            }

            token.Status = QueueStatus.Called;
            token.CalledAt = now;
            return null;
        });
    }

    public Task<QueueResult> SkipAsync(long queueTokenId, string? userId)
    {
        return ChangeAsync(queueTokenId, (queue, token, now) =>
        {
            if (token.Status != QueueStatus.Called)
            {
                return $"Only the called patient can be skipped. Token #{token.TokenNumber} is {token.Status}.";
            }

            token.Status = QueueStatus.Skipped;
            return null;
        });
    }

    public Task<QueueResult> RecallAsync(long queueTokenId, string? userId)
    {
        return ChangeAsync(queueTokenId, (queue, token, now) =>
        {
            if (token.Status != QueueStatus.Skipped)
            {
                return $"Only a Skipped token can be recalled. Token #{token.TokenNumber} is {token.Status}.";
            }

            var busy = BusyError(queue, token);

            if (busy is not null)
            {
                return busy;
            }

            token.Status = QueueStatus.Called;
            token.CalledAt = now;
            return null;
        });
    }

    public async Task<QueueResult> CompleteAsync(long queueTokenId, string? userId)
    {
        long? appointmentId = null;

        var result = await ChangeAsync(queueTokenId, (queue, token, now) =>
        {
            if (token.Status != QueueStatus.Called)
            {
                return $"Only the called patient can be marked Done. Token #{token.TokenNumber} is {token.Status}.";
            }

            token.Status = QueueStatus.Completed;
            token.CompletedAt = now;
            appointmentId = token.AppointmentId;
            return null;
        },
        async (token, now) =>
        {
            // Same transaction: the appointment becomes Completed too.
            if (appointmentId.HasValue)
            {
                var appointment = await _appointmentRepository.GetForUpdateAsync(appointmentId.Value);

                if (appointment is not null && appointment.Status == AppointmentStatus.Confirmed)
                {
                    AddHistory(appointment, appointment.Status, AppointmentStatus.Completed, userId, now,
                        $"Seen by doctor. Token #{token.TokenNumber} done");
                    appointment.Status = AppointmentStatus.Completed;
                    appointment.UpdatedAt = now;
                }
            }
        });

        return result;
    }

    // ---------------- Waiting-room display ----------------

    public async Task<List<QueueDisplayItem>> GetDisplayAsync(int? branchId)
    {
        var tokens = await _repository.GetDayAsync(DateTime.Today, branchId);
        var nextCount = await _settings.GetIntAsync(SettingKeys.QueueDisplayNextCount);   // Task 15 setting

        return tokens
            .GroupBy(t => t.DoctorBranchDepartmentId)
            .Select(g =>
            {
                var first = g.First().DoctorBranchDepartment;
                var current = g.Where(t => t.Status == QueueStatus.Called)
                               .OrderByDescending(t => t.CalledAt)
                               .FirstOrDefault();
                var waiting = CallingOrder(g.Where(t => t.Status == QueueStatus.Waiting)).ToList();

                return new QueueDisplayItem
                {
                    DoctorBranchDepartmentId = g.Key,
                    DoctorName = first.Doctor?.FullName ?? "",
                    BranchName = first.BranchDepartment?.Branch?.BranchName ?? "",
                    DepartmentName = first.BranchDepartment?.Department?.DepartmentName ?? "",
                    NowServing = current?.TokenNumber,
                    NowServingUrgent = current?.Priority == QueuePriority.Urgent,
                    CalledAt = current?.CalledAt,
                    Next = waiting.Take(nextCount).Select(t => t.TokenNumber).ToList(),
                    WaitingCount = waiting.Count,
                    CompletedCount = g.Count(t => t.Status == QueueStatus.Completed)
                };
            })
            .OrderBy(x => x.DepartmentName)
            .ThenBy(x => x.DoctorName)
            .ToList();
    }

    // ---------------- Helpers ----------------

    // Locks the token's queue, runs the change, saves. change returns an error message or null.
    private async Task<QueueResult> ChangeAsync(
        long queueTokenId,
        Func<List<QueueToken>, QueueToken, DateTime, string?> change,
        Func<QueueToken, DateTime, Task>? after = null)
    {
        var info = await _repository.GetReadOnlyAsync(queueTokenId);

        if (info is null)
        {
            return QueueResult.Fail("Token not found.");
        }

        return await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var now = DateTime.Now;
            var queue = await _repository.LockQueueAsync(info.DoctorBranchDepartmentId, info.TokenDate);
            var token = queue.FirstOrDefault(t => t.QueueTokenId == queueTokenId);

            if (token is null)
            {
                return QueueResult.Fail("Token not found.");
            }

            if (token.TokenDate.Date != DateTime.Today)
            {
                return QueueResult.Fail("This token is from another day. Only today's queue can be changed.");
            }

            var error = change(queue, token, now);

            if (error is not null)
            {
                return QueueResult.Fail(error);
            }

            if (after is not null)
            {
                await after(token, now);
            }

            await _repository.SaveAsync();
            return QueueResult.Ok(token);
        }));
    }

    // Only one patient per doctor can be with the doctor (Called) at a time.
    private static string? BusyError(IEnumerable<QueueToken> queue, QueueToken? except)
    {
        var current = queue.FirstOrDefault(t => t.Status == QueueStatus.Called && t != except);

        return current is null
            ? null
            : $"Token #{current.TokenNumber} is with the doctor now. Press Done or Skip for it first.";
    }

    // Urgent first, then lowest token number.
    private static IEnumerable<QueueToken> CallingOrder(IEnumerable<QueueToken> tokens)
    {
        return tokens
            .OrderBy(t => t.Priority == QueuePriority.Urgent ? 0 : 1)
            .ThenBy(t => t.TokenNumber);
    }

    private static QueueToken NewToken(List<QueueToken> lockedQueue, int doctorBranchDepartmentId, int patientId,
                                       long? appointmentId, string priority, DateTime today, DateTime now)
    {
        // Cancelled tokens keep their number, so the next number is always max + 1.
        var number = lockedQueue.Count == 0 ? 1 : lockedQueue.Max(t => t.TokenNumber) + 1;

        return new QueueToken
        {
            AppointmentId = appointmentId,
            PatientId = patientId,
            DoctorBranchDepartmentId = doctorBranchDepartmentId,
            TokenDate = today,
            TokenNumber = number,
            Priority = priority,
            Status = QueueStatus.Waiting,
            CreatedAt = now
        };
    }

    private static string ValidPriority(string? priority)
    {
        return QueuePriority.All.Contains(priority) ? priority! : QueuePriority.Normal;
    }

    private static void AddHistory(Appointment appointment, string? oldStatus, string newStatus,
                                   string? userId, DateTime now, string reason)
    {
        appointment.AppointmentStatusHistories.Add(new AppointmentStatusHistory
        {
            AppointmentId = appointment.AppointmentId,
            OldStatus = oldStatus,
            NewStatus = newStatus,
            ChangedByUserId = userId,
            ChangedAt = now,
            Reason = reason.Length > 500 ? reason[..500] : reason
        });
    }

    // Turns database conflicts into a friendly message.
    private static async Task<QueueResult> SafeAsync(Func<Task<QueueResult>> action)
    {
        try
        {
            return await action();
        }
        catch (DbUpdateConcurrencyException)
        {
            return QueueResult.Fail("This was changed by someone else at the same time. Please reload and try again.");
        }
        catch (DbUpdateException)
        {
            return QueueResult.Fail("Could not save. Please try again.");
        }
    }
}
