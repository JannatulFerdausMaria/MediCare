using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IInvoiceRepository
{
    Task<Invoice?> GetByIdAsync(long invoiceId);
    Task<IEnumerable<Invoice>> GetAllAsync();
    Task AddAsync(Invoice entity);
    Task UpdateAsync(Invoice entity);
    Task DeleteAsync(long invoiceId);

    // ---- Billing & Invoice module (Task 10) ----

    // Runs the work inside one database transaction. If the work throws, everything is rolled back.
    Task<T> RunInTransactionAsync<T>(Func<Task<T>> work);

    // Locks one appointment row (UPDLOCK) until the transaction ends, so two clicks on
    // "Create Invoice" cannot make two invoices for the same visit.
    Task<Appointment?> LockAppointmentAsync(long appointmentId);

    // Appointment with patient, doctor, branch and department (read-only).
    Task<Appointment?> GetAppointmentAsync(long appointmentId);

    // Consultation of an appointment (or null). Read-only.
    Task<Consultation?> GetConsultationByAppointmentAsync(long appointmentId);

    // Locks one invoice row (UPDLOCK) until the transaction ends and returns it tracked, with its items.
    // Every change (items, discount, finalize, cancel) takes this lock first, so they never overlap.
    Task<Invoice?> LockForUpdateAsync(long invoiceId);

    // One invoice with items, patient, branch, appointment (doctor, department), consultation,
    // payments and refunds. Read-only.
    Task<Invoice?> GetDetailsAsync(long invoiceId);

    // Invoices of one appointment, newest first (read-only).
    Task<List<Invoice>> GetByAppointmentAsync(long appointmentId);

    // Invoices of one patient, newest first (read-only). finalizedOnly = hide Draft / PendingApproval
    // and invoices cancelled before they were finalized.
    Task<List<Invoice>> GetByPatientAsync(int patientId, bool finalizedOnly);

    // Staff list. date = invoice created / issued on that day. text = invoice no, patient name / no / phone.
    Task<List<Invoice>> SearchAsync(DateTime? date, string? status, string? text, int? branchId);

    // Appointments of one day (slot date) in the given statuses, with patient, doctor, branch and their invoices.
    Task<List<Appointment>> GetAppointmentsForBillingAsync(DateTime date, string[] statuses, int? branchId);

    // Active price-list rows of one branch, by name.
    Task<List<BranchService>> GetActiveServicesAsync(int branchId);

    Task<BranchService?> GetServiceAsync(int branchServiceId);

    // Active SystemSetting values whose key starts with the prefix (key -> value).
    Task<Dictionary<string, string?>> GetSettingsAsync(string keyPrefix);

    // Audit rows written for one invoice, newest first.
    Task<List<AuditLog>> GetAuditsAsync(long invoiceId);

    // Task 18: loads the policy of a tracked insurance claim (provider name for the insurer payment).
    Task LoadPolicyAsync(InsuranceClaim claim);

    // Adds / removes rows (saved by SaveAsync).
    void Add(Invoice invoice);
    void Add(InvoiceItem item);
    void Add(AuditLog auditLog);
    void Remove(InvoiceItem item);

    // Save all tracked changes.
    Task SaveAsync();
}
