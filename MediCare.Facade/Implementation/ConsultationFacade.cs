using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class ConsultationFacade : IConsultationFacade
{
    private readonly IConsultationRepository _repository;

    public ConsultationFacade(IConsultationRepository repository)
    {
        _repository = repository;
    }

    public Task<Consultation?> GetByIdAsync(long consultationId)
    {
        return _repository.GetByIdAsync(consultationId);
    }

    public Task<IEnumerable<Consultation>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(Consultation entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(Consultation entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(long consultationId)
    {
        return _repository.DeleteAsync(consultationId);
    }
}
