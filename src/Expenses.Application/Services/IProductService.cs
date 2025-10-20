using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Expenses.Application.DTOs;

namespace Expenses.Application.Services;

public interface IProductService
{
    Task<ProductResponse> CreateAsync(ProductCreateRequest request);
    Task<ProductResponse?> UpdateAsync(Guid id, ProductUpdateRequest request);
    Task<bool> DeleteAsync(Guid id);
    Task<ProductResponse?> GetAsync(Guid id);
    Task<IReadOnlyList<ProductResponse>> ListAsync();
}
