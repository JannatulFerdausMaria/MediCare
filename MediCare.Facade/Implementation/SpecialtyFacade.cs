using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class SpecialtyFacade : ISpecialtyFacade
{
    private readonly ISpecialtyRepository _repository;

    public SpecialtyFacade(ISpecialtyRepository repository)
    {
        _repository = repository;
    }

    public Task<Specialty?> GetByIdAsync(int specialtyId)
    {
        return _repository.GetByIdAsync(specialtyId);
    }

    public Task<IEnumerable<Specialty>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(Specialty entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(Specialty entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(int specialtyId)
    {
        return _repository.DeleteAsync(specialtyId);
    }
}
