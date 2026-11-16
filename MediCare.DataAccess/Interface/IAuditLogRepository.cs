using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IAuditLogRepository
{
    Task<AuditLog?> GetByIdAsync(long auditLogId);
    Task<IEnumerable<AuditLog>> GetAllAsync();
    Task AddAsync(AuditLog entity);
    Task UpdateAsync(AuditLog entity);
    Task DeleteAsync(long auditLogId);
}
