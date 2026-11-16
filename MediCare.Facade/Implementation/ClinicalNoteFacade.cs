using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class ClinicalNoteFacade : IClinicalNoteFacade
{
    private readonly IClinicalNoteRepository _repository;

    public ClinicalNoteFacade(IClinicalNoteRepository repository)
    {
        _repository = repository;
    }

    public Task<ClinicalNote?> GetByIdAsync(long clinicalNoteId)
    {
        return _repository.GetByIdAsync(clinicalNoteId);
    }

    public Task<IEnumerable<ClinicalNote>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(ClinicalNote entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(ClinicalNote entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(long clinicalNoteId)
    {
        return _repository.DeleteAsync(clinicalNoteId);
    }
}
