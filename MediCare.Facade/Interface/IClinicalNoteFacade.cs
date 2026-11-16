namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IClinicalNoteFacade
{
    Task<ClinicalNote?> GetByIdAsync(long clinicalNoteId);
    Task<IEnumerable<ClinicalNote>> GetAllAsync();
    Task AddAsync(ClinicalNote entity);
    Task UpdateAsync(ClinicalNote entity);
    Task DeleteAsync(long clinicalNoteId);
}
