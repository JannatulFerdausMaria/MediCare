using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IPrescriptionRepository
{
    Task<Prescription?> GetByIdAsync(long prescriptionId);
    Task<IEnumerable<Prescription>> GetAllAsync();
    Task AddAsync(Prescription entity);
    Task UpdateAsync(Prescription entity);
    Task DeleteAsync(long prescriptionId);
}
