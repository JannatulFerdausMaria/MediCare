using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class PrescriptionFacade : IPrescriptionFacade
{
    private readonly IPrescriptionRepository _repository;

    public PrescriptionFacade(IPrescriptionRepository repository)
    {
        _repository = repository;
    }

    public Task<Prescription?> GetByIdAsync(long prescriptionId)
    {
        return _repository.GetByIdAsync(prescriptionId);
    }

    public Task<IEnumerable<Prescription>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(Prescription entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(Prescription entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(long prescriptionId)
    {
        return _repository.DeleteAsync(prescriptionId);
    }
}
