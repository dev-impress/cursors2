using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Expenses.Application.DTOs;
using Expenses.Application.Services;
using Expenses.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Expenses.Domain.Entities;

namespace Expenses.Infrastructure.Services;

public class ProductService : IProductService
{
    private readonly AppDbContext _db;

    public ProductService(AppDbContext db) { _db = db; }

    public async Task<ProductResponse> CreateAsync(ProductCreateRequest request)
    {
        var entity = new Product
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Sku = request.Sku,
            CategoryId = request.CategoryId,
            CreatedUtc = DateTime.UtcNow
        };
        _db.Products.Add(entity);
        await _db.SaveChangesAsync();
        var categoryName = await _db.Categories.Where(c => c.Id == entity.CategoryId).Select(c => c.Name).FirstOrDefaultAsync();
        return new ProductResponse(entity.Id, entity.Name, entity.Sku, entity.CategoryId, categoryName);
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var entity = await _db.Products.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return false;
        _db.Products.Remove(entity);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<ProductResponse?> GetAsync(Guid id)
    {
        var e = await _db.Products.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (e == null) return null;
        var categoryName = await _db.Categories.Where(c => c.Id == e.CategoryId).Select(c => c.Name).FirstOrDefaultAsync();
        return new ProductResponse(e.Id, e.Name, e.Sku, e.CategoryId, categoryName);
    }

    public async Task<IReadOnlyList<ProductResponse>> ListAsync()
    {
        var list = await _db.Products.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
        var cats = await _db.Categories.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Name);
        return list.Select(e => new ProductResponse(e.Id, e.Name, e.Sku, e.CategoryId, e.CategoryId.HasValue && cats.ContainsKey(e.CategoryId.Value) ? cats[e.CategoryId.Value] : null)).ToList();
    }

    public async Task<ProductResponse?> UpdateAsync(Guid id, ProductUpdateRequest request)
    {
        var entity = await _db.Products.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return null;
        entity.Name = request.Name;
        entity.Sku = request.Sku;
        entity.CategoryId = request.CategoryId;
        await _db.SaveChangesAsync();
        var categoryName = await _db.Categories.Where(c => c.Id == entity.CategoryId).Select(c => c.Name).FirstOrDefaultAsync();
        return new ProductResponse(entity.Id, entity.Name, entity.Sku, entity.CategoryId, categoryName);
    }
}
