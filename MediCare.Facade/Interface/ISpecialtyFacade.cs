namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface ISpecialtyFacade
{
    Task<Specialty?> GetByIdAsync(int specialtyId);
    Task<IEnumerable<Specialty>> GetAllAsync();
    Task AddAsync(Specialty entity);
    Task UpdateAsync(Specialty entity);
    Task DeleteAsync(int specialtyId);
}
