using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using System.Text.Json;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class FeedbackFacade : IFeedbackFacade
{
    private readonly IFeedbackRepository _repository;

    public FeedbackFacade(IFeedbackRepository repository)
    {
        _repository = repository;
    }

    public Task<Feedback?> GetByIdAsync(long feedbackId)
    {
        return _repository.GetByIdAsync(feedbackId);
    }

    public Task<IEnumerable<Feedback>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(Feedback entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(Feedback entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(long feedbackId)
    {
        return _repository.DeleteAsync(feedbackId);
    }

    // ---- Patient feedback after a completed visit (Task 13, FR-60) ----

    public async Task<PatientFeedbackPage> GetPatientPageAsync(int patientId)
    {
        var page = new PatientFeedbackPage
        {
            Given = await _repository.GetByPatientAsync(patientId)
        };

        var answered = page.Given.Where(f => f.AppointmentId.HasValue).Select(f => f.AppointmentId!.Value).ToHashSet();
        var visits = await _repository.GetCompletedAppointmentsAsync(patientId, DateTime.Today.AddDays(-FeedbackRules.AllowedDays));

        page.Waiting = visits
            .Where(a => !answered.Contains(a.AppointmentId))
            .Select(a => new PatientFeedbackItem { Appointment = a })
            .ToList();

        return page;
    }

    public async Task<PatientFeedbackItem?> GetPatientItemAsync(int patientId, long appointmentId)
    {
        var appointment = await _repository.GetPatientAppointmentAsync(patientId, appointmentId);
        if (appointment is null)
        {
            return null;
        }

        var given = (await _repository.GetByPatientAsync(patientId)).FirstOrDefault(f => f.AppointmentId == appointmentId);

        return new PatientFeedbackItem
        {
            Appointment = appointment,
            Feedback = given,
            CannotGiveReason = given is not null ? null : WhyNot(appointment)
        };
    }

    // Null = feedback can be given for this visit.
    private static string? WhyNot(Appointment appointment)
    {
        if (appointment.Status != AppointmentStatus.Completed)
        {
            return "Feedback can be given only after the visit is completed.";
        }

        if (appointment.ScheduleSlot.SlotDate.Date < DateTime.Today.AddDays(-FeedbackRules.AllowedDays))
        {
            return $"Feedback can be given within {FeedbackRules.AllowedDays} days of the visit.";
        }

        return null;
    }

    public async Task<SimpleResult> GiveAsync(int patientId, long appointmentId, int rating, string? category, string? comment,
        string userId, string? ipAddress)
    {
        if (rating < FeedbackRules.MinRating || rating > FeedbackRules.MaxRating)
        {
            return SimpleResult.Fail($"Please choose a rating from {FeedbackRules.MinRating} to {FeedbackRules.MaxRating} stars.");
        }

        category = string.IsNullOrWhiteSpace(category) ? null : category.Trim();
        if (category is not null && !FeedbackCategory.All.Contains(category))
        {
            return SimpleResult.Fail("Please choose a category from the list.");
        }

        comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        if (comment is not null && comment.Length > FeedbackRules.MaxCommentLength)
        {
            return SimpleResult.Fail($"Comment can be at most {FeedbackRules.MaxCommentLength} characters.");
        }

        var appointment = await _repository.GetPatientAppointmentAsync(patientId, appointmentId);
        if (appointment is null)
        {
            return SimpleResult.Fail("Appointment not found.");
        }

        var reason = WhyNot(appointment);
        if (reason is not null)
        {
            return SimpleResult.Fail(reason);
        }

        if (await _repository.ExistsForAppointmentAsync(appointmentId))
        {
            return SimpleResult.Fail("You have already given feedback for this visit. Thank you!");
        }

        var feedback = new Feedback
        {
            PatientId = patientId,
            AppointmentId = appointmentId,
            Rating = (byte)rating,
            Category = category,
            Comment = comment,
            CreatedAt = DateTime.Now
        };

        _repository.Add(feedback);
        await _repository.SaveAsync();

        _repository.Add(new AuditLog
        {
            UserId = userId,
            Action = ReportAudit.FeedbackGiven,
            EntityName = nameof(Feedback),
            EntityId = feedback.FeedbackId.ToString(),
            NewValues = JsonSerializer.Serialize(new { appointment.AppointmentNo, Rating = rating, Category = category }),
            IPAddress = ipAddress,
            CreatedAt = DateTime.Now
        });
        await _repository.SaveAsync();

        return SimpleResult.Ok();
    }
}
