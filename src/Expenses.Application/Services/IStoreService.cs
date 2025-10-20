using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Expenses.Application.DTOs;

namespace Expenses.Application.Services;

public interface IStoreService
{
    Task<StoreResponse> CreateAsync(StoreCreateRequest request);
    Task<StoreResponse?> UpdateAsync(Guid id, StoreUpdateRequest request);
    Task<bool> DeleteAsync(Guid id);
    Task<StoreResponse?> GetAsync(Guid id);
    Task<IReadOnlyList<StoreResponse>> ListAsync();
}
