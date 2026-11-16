using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface ISpecialtyRepository
{
    Task<Specialty?> GetByIdAsync(int specialtyId);
    Task<IEnumerable<Specialty>> GetAllAsync();
    Task AddAsync(Specialty entity);
    Task UpdateAsync(Specialty entity);
    Task DeleteAsync(int specialtyId);
}
