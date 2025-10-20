using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Expenses.Application.DTOs;
using Expenses.Application.Services;
using Expenses.Domain.Entities;
using Expenses.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Expenses.Infrastructure.Services;

public class CategoryService : ICategoryService
{
    private readonly AppDbContext _db;

    public CategoryService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<CategoryResponse> CreateAsync(CategoryCreateRequest request)
    {
        var entity = new Category
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Type = request.Type,
            CreatedUtc = DateTime.UtcNow
        };
        _db.Categories.Add(entity);
        await _db.SaveChangesAsync();
        return new CategoryResponse(entity.Id, entity.Name, entity.Type);
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var entity = await _db.Categories.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return false;
        _db.Categories.Remove(entity);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<CategoryResponse?> GetAsync(Guid id)
    {
        var e = await _db.Categories.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return e == null ? null : new CategoryResponse(e.Id, e.Name, e.Type);
    }

    public async Task<IReadOnlyList<CategoryResponse>> ListAsync(CategoryType? type = null)
    {
        var query = _db.Categories.AsNoTracking().AsQueryable();
        if (type.HasValue) query = query.Where(x => x.Type == type.Value);
        var list = await query.OrderBy(x => x.Name).ToListAsync();
        return list.Select(x => new CategoryResponse(x.Id, x.Name, x.Type)).ToList();
    }

    public async Task<CategoryResponse?> UpdateAsync(Guid id, CategoryUpdateRequest request)
    {
        var entity = await _db.Categories.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return null;
        entity.Name = request.Name;
        entity.UpdatedUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return new CategoryResponse(entity.Id, entity.Name, entity.Type);
    }
}
