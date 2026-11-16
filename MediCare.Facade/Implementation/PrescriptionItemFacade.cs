using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class PrescriptionItemFacade : IPrescriptionItemFacade
{
    private readonly IPrescriptionItemRepository _repository;

    public PrescriptionItemFacade(IPrescriptionItemRepository repository)
    {
        _repository = repository;
    }

    public Task<PrescriptionItem?> GetByIdAsync(long prescriptionItemId)
    {
        return _repository.GetByIdAsync(prescriptionItemId);
    }

    public Task<IEnumerable<PrescriptionItem>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(PrescriptionItem entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(PrescriptionItem entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(long prescriptionItemId)
    {
        return _repository.DeleteAsync(prescriptionItemId);
    }
}
