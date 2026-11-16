using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IConsultationRepository
{
    Task<Consultation?> GetByIdAsync(long consultationId);
    Task<IEnumerable<Consultation>> GetAllAsync();
    Task AddAsync(Consultation entity);
    Task UpdateAsync(Consultation entity);
    Task DeleteAsync(long consultationId);
}
