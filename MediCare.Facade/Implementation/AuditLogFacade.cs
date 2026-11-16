using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class AuditLogFacade : IAuditLogFacade
{
    private readonly IAuditLogRepository _repository;

    public AuditLogFacade(IAuditLogRepository repository)
    {
        _repository = repository;
    }

    public Task<AuditLog?> GetByIdAsync(long auditLogId)
    {
        return _repository.GetByIdAsync(auditLogId);
    }

    public Task<IEnumerable<AuditLog>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(AuditLog entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(AuditLog entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(long auditLogId)
    {
        return _repository.DeleteAsync(auditLogId);
    }
}
