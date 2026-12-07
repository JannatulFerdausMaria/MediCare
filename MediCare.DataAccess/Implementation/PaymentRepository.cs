using Microsoft.EntityFrameworkCore;
using MediCare.Entities;
using MediCare.DataAccess.Interface;
using MediCare.Framework;

namespace MediCare.DataAccess.Implementation;

public class PaymentRepository : IPaymentRepository
{
    private readonly ApplicationDbContext _context;

    public PaymentRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Payment?> GetByIdAsync(long paymentId)
    {
        return await _context.Set<Payment>().FindAsync(paymentId);
    }

    public async Task<IEnumerable<Payment>> GetAllAsync()
    {
        return await _context.Set<Payment>().ToListAsync();
    }

    public async Task AddAsync(Payment entity)
    {
        await _context.Set<Payment>().AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Payment entity)
    {
        _context.Set<Payment>().Update(entity);
        await _context.SaveChangesAsync();
    }

    // ---------------- Payment & Refund module (Task 11) ----------------

    public async Task<long?> FindInvoiceIdByGatewayTxnAsync(string gatewayName, string gatewayTxnId)
    {
        return await _context.Set<Payment>()
            .AsNoTracking()
            .Where(p => p.GatewayName == gatewayName && p.GatewayTxnId == gatewayTxnId)
            .Select(p => (long?)p.InvoiceId)
            .FirstOrDefaultAsync();
    }

    public async Task<Payment?> GetByGatewayTxnAsync(string gatewayName, string gatewayTxnId)
    {
        return await _context.Set<Payment>()
            .AsNoTracking()
            .Include(p => p.Invoice)
                .ThenInclude(i => i.Patient)
            .Include(p => p.Invoice)
                .ThenInclude(i => i.Branch)
            .FirstOrDefaultAsync(p => p.GatewayName == gatewayName && p.GatewayTxnId == gatewayTxnId);
    }

    public async Task<Payment?> GetReceiptAsync(long paymentId)
    {
        return await _context.Set<Payment>()
            .AsNoTracking()
            .Include(p => p.Invoice)
                .ThenInclude(i => i.Patient)
            .Include(p => p.Invoice)
                .ThenInclude(i => i.Branch)
            .Include(p => p.Refunds)
                .ThenInclude(r => r.RequestedByUser)
            .Include(p => p.Refunds)
                .ThenInclude(r => r.ApprovedByUser)
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.PaymentId == paymentId);
    }

    public async Task<bool> ReferenceUsedAsync(string paymentMethod, string reference)
    {
        return await _context.Set<Payment>()
            .AsNoTracking()
            .AnyAsync(p => p.PaymentMethod == paymentMethod &&
                           p.GatewayTxnId == reference &&
                           p.Status == PaymentStatus.Successful);
    }

    public async Task<List<Payment>> SearchAsync(DateTime? date, string? method, string? status, string? text)
    {
        var query = _context.Set<Payment>()
            .AsNoTracking()
            .Include(p => p.Invoice)
                .ThenInclude(i => i.Patient)
            .Include(p => p.Refunds)
            .AsQueryable();

        if (date.HasValue)
        {
            var from = date.Value.Date;
            var to = from.AddDays(1);
            query = query.Where(p => (p.PaidAt ?? p.CreatedAt) >= from && (p.PaidAt ?? p.CreatedAt) < to);
        }

        if (!string.IsNullOrWhiteSpace(method))
        {
            query = query.Where(p => p.PaymentMethod == method);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(p => p.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(text))
        {
            var t = text.Trim();
            query = query.Where(p => p.Invoice.InvoiceNo.Contains(t) ||
                                     (p.GatewayTxnId != null && p.GatewayTxnId.Contains(t)) ||
                                     p.Invoice.Patient.FullName.Contains(t) ||
                                     p.Invoice.Patient.PatientNo.Contains(t) ||
                                     p.Invoice.Patient.Phone.Contains(t));
        }

        return await query
            .OrderByDescending(p => p.PaymentId)
            .Take(500)
            .AsSplitQuery()
            .ToListAsync();
    }

    public async Task<List<Refund>> GetRefundsAsync(DateTime? date, string? status)
    {
        var query = _context.Set<Refund>()
            .AsNoTracking()
            .Include(r => r.Payment)
                .ThenInclude(p => p.Invoice)
                    .ThenInclude(i => i.Patient)
            .Include(r => r.RequestedByUser)
            .Include(r => r.ApprovedByUser)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(r => r.Status == status);
        }

        if (date.HasValue)
        {
            var from = date.Value.Date;
            var to = from.AddDays(1);
            query = query.Where(r => (r.ApprovedAt ?? r.RequestedAt) >= from && (r.ApprovedAt ?? r.RequestedAt) < to);
        }

        return await query
            .OrderByDescending(r => r.RefundId)
            .Take(500)
            .AsSplitQuery()
            .ToListAsync();
    }

    public async Task<Refund?> GetRefundAsync(long refundId)
    {
        return await _context.Set<Refund>()
            .AsNoTracking()
            .Include(r => r.Payment)
            .FirstOrDefaultAsync(r => r.RefundId == refundId);
    }

    public void Add(Payment payment) => _context.Set<Payment>().Add(payment);

    public void Add(Refund refund) => _context.Set<Refund>().Add(refund);

    public async Task DeleteAsync(long paymentId)
    {
        var entity = await _context.Set<Payment>().FindAsync(paymentId);

        if (entity is not null)
        {
            _context.Set<Payment>().Remove(entity);
            await _context.SaveChangesAsync();
        }
    }
}
