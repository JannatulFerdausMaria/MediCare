namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IPrescriptionItemFacade
{
    Task<PrescriptionItem?> GetByIdAsync(long prescriptionItemId);
    Task<IEnumerable<PrescriptionItem>> GetAllAsync();
    Task AddAsync(PrescriptionItem entity);
    Task UpdateAsync(PrescriptionItem entity);
    Task DeleteAsync(long prescriptionItemId);
}
