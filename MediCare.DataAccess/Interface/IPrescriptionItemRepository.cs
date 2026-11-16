using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

public interface IPrescriptionItemRepository
{
    Task<PrescriptionItem?> GetByIdAsync(long prescriptionItemId);
    Task<IEnumerable<PrescriptionItem>> GetAllAsync();
    Task AddAsync(PrescriptionItem entity);
    Task UpdateAsync(PrescriptionItem entity);
    Task DeleteAsync(long prescriptionItemId);
}
