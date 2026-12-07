using MediCare.Entities;

namespace MediCare.Facade.Models;

/// <summary>
/// Result of a booking action (book, confirm, cancel, reschedule).
/// Success = false means nothing was saved; Error tells the user why.
/// </summary>
public class AppointmentResult
{
    public bool Success { get; private set; }
    public string? Error { get; private set; }
    public Appointment? Appointment { get; private set; }

    public static AppointmentResult Ok(Appointment appointment) =>
        new() { Success = true, Appointment = appointment };

    public static AppointmentResult Fail(string error) =>
        new() { Success = false, Error = error };
}
