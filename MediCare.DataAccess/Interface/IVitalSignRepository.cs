using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IVitalSignRepository
{
    Task<VitalSign?> GetByIdAsync(long vitalSignId);
    Task<IEnumerable<VitalSign>> GetAllAsync();
    Task AddAsync(VitalSign entity);
    Task UpdateAsync(VitalSign entity);
    Task DeleteAsync(long vitalSignId);
}
