using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Framework;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

public class BranchServiceFacade : IBranchServiceFacade
{
    private readonly IBranchServiceRepository _repository;

    public BranchServiceFacade(IBranchServiceRepository repository)
    {
        _repository = repository;
    }

    public Task<BranchService?> GetByIdAsync(int branchServiceId)
    {
        return _repository.GetByIdAsync(branchServiceId);
    }

    public Task<IEnumerable<BranchService>> GetAllAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task AddAsync(BranchService entity)
    {
        return _repository.AddAsync(entity);
    }

    public Task UpdateAsync(BranchService entity)
    {
        return _repository.UpdateAsync(entity);
    }

    public Task DeleteAsync(int branchServiceId)
    {
        return _repository.DeleteAsync(branchServiceId);
    }

    // ---------------- Price list (Task 10) ----------------

    public Task<List<BranchService>> GetListAsync(int? branchId) => _repository.GetListAsync(branchId);

    public async Task<string?> SaveAsync(BranchService input)
    {
        var code = (input.ServiceCode ?? "").Trim().ToUpperInvariant();
        var name = (input.ServiceName ?? "").Trim();
        var description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();

        BranchService? existing = null;

        if (input.BranchServiceId != 0)
        {
            existing = await _repository.GetByIdAsync(input.BranchServiceId);
            if (existing is null) return "Service not found.";
            input.BranchId = existing.BranchId;   // branch is not changed on edit (code is unique per branch)
        }

        if (input.BranchId <= 0) return "Choose a branch.";
        if (code.Length == 0 || code.Length > 30) return "Code is required (at most 30 characters).";
        if (name.Length == 0 || name.Length > 150) return "Service name is required (at most 150 characters).";
        if (description is { Length: > 500 }) return "Description can be at most 500 characters.";

        if (input.BasePrice < 0 || input.BasePrice > BillingRules.MaxUnitPrice)
        {
            return $"Price must be 0 to {BillingRules.MaxUnitPrice:0}.";
        }

        if (await _repository.CodeExistsAsync(input.BranchId, code, input.BranchServiceId))
        {
            return $"Code {code} is already used in this branch.";
        }

        var price = Math.Round(input.BasePrice, 2, MidpointRounding.AwayFromZero);

        if (existing is null)
        {
            await _repository.AddAsync(new BranchService
            {
                BranchId = input.BranchId,
                ServiceCode = code,
                ServiceName = name,
                Description = description,
                BasePrice = price,
                IsActive = true,
                CreatedAt = DateTime.Now
            });

            return null;
        }

        existing.ServiceCode = code;
        existing.ServiceName = name;
        existing.Description = description;
        existing.BasePrice = price;

        await _repository.UpdateAsync(existing);
        return null;
    }

    public async Task<bool> SetActiveAsync(int branchServiceId, bool isActive)
    {
        var existing = await _repository.GetByIdAsync(branchServiceId);

        if (existing is null) return false;

        existing.IsActive = isActive;
        await _repository.UpdateAsync(existing);
        return true;
    }
}
