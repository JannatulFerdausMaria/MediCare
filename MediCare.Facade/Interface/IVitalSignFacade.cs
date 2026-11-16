namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IVitalSignFacade
{
    Task<VitalSign?> GetByIdAsync(long vitalSignId);
    Task<IEnumerable<VitalSign>> GetAllAsync();
    Task AddAsync(VitalSign entity);
    Task UpdateAsync(VitalSign entity);
    Task DeleteAsync(long vitalSignId);
}
