using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class VitalSignFacade : IVitalSignFacade
{
    private readonly IVitalSignRepository _repository;

    public VitalSignFacade(IVitalSignRepository repository)
    {
        _repository = repository;
    }

    public Task<VitalSign?> GetByIdAsync(long vitalSignId)
    {
        return _repository.GetByIdAsync(vitalSignId);
    }

    public Task<IEnumerable<VitalSign>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(VitalSign entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(VitalSign entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(long vitalSignId)
    {
        return _repository.DeleteAsync(vitalSignId);
    }
}
