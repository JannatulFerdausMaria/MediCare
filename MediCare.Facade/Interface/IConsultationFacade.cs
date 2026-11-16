namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IConsultationFacade
{
    Task<Consultation?> GetByIdAsync(long consultationId);
    Task<IEnumerable<Consultation>> GetAllAsync();
    Task AddAsync(Consultation entity);
    Task UpdateAsync(Consultation entity);
    Task DeleteAsync(long consultationId);
}
