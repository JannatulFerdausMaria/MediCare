namespace MediCare.Facade.Interface;

using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Entities;

public interface IFeedbackFacade
{
    Task<Feedback?> GetByIdAsync(long feedbackId);
    Task<IEnumerable<Feedback>> GetAllAsync();
    Task AddAsync(Feedback entity);
    Task UpdateAsync(Feedback entity);
    Task DeleteAsync(long feedbackId);
}
