namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IAuditLogFacade
{
    Task<AuditLog?> GetByIdAsync(long auditLogId);
    Task<IEnumerable<AuditLog>> GetAllAsync();
    Task AddAsync(AuditLog entity);
    Task UpdateAsync(AuditLog entity);
    Task DeleteAsync(long auditLogId);
}
