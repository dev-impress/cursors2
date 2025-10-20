using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Expenses.Application.DTOs;
using Expenses.Domain.Entities;

namespace Expenses.Application.Services;

public interface ICategoryService
{
    Task<CategoryResponse> CreateAsync(CategoryCreateRequest request);
    Task<CategoryResponse?> UpdateAsync(Guid id, CategoryUpdateRequest request);
    Task<bool> DeleteAsync(Guid id);
    Task<CategoryResponse?> GetAsync(Guid id);
    Task<IReadOnlyList<CategoryResponse>> ListAsync(CategoryType? type = null);
}
