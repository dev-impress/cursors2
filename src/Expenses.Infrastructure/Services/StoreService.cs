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

public class StoreService : IStoreService
{
    private readonly AppDbContext _db;

    public StoreService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<StoreResponse> CreateAsync(StoreCreateRequest request)
    {
        var entity = new Store
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Inn = request.Inn,
            Address = request.Address,
            CategoryId = request.CategoryId,
            CreatedUtc = DateTime.UtcNow
        };
        _db.Stores.Add(entity);
        await _db.SaveChangesAsync();
        var categoryName = await _db.Categories.Where(c => c.Id == entity.CategoryId).Select(c => c.Name).FirstOrDefaultAsync();
        return new StoreResponse(entity.Id, entity.Name, entity.Inn, entity.Address, entity.CategoryId, categoryName);
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var entity = await _db.Stores.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return false;
        _db.Stores.Remove(entity);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<StoreResponse?> GetAsync(Guid id)
    {
        var e = await _db.Stores.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (e == null) return null;
        var categoryName = await _db.Categories.Where(c => c.Id == e.CategoryId).Select(c => c.Name).FirstOrDefaultAsync();
        return new StoreResponse(e.Id, e.Name, e.Inn, e.Address, e.CategoryId, categoryName);
    }

    public async Task<IReadOnlyList<StoreResponse>> ListAsync()
    {
        var list = await _db.Stores.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
        var cats = await _db.Categories.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Name);
        return list.Select(e => new StoreResponse(e.Id, e.Name, e.Inn, e.Address, e.CategoryId, e.CategoryId.HasValue && cats.ContainsKey(e.CategoryId.Value) ? cats[e.CategoryId.Value] : null)).ToList();
    }

    public async Task<StoreResponse?> UpdateAsync(Guid id, StoreUpdateRequest request)
    {
        var entity = await _db.Stores.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return null;
        entity.Name = request.Name;
        entity.Inn = request.Inn;
        entity.Address = request.Address;
        entity.CategoryId = request.CategoryId;
        entity.UpdatedUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        var categoryName = await _db.Categories.Where(c => c.Id == entity.CategoryId).Select(c => c.Name).FirstOrDefaultAsync();
        return new StoreResponse(entity.Id, entity.Name, entity.Inn, entity.Address, entity.CategoryId, categoryName);
    }
}
