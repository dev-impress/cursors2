using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Expenses.Application.DTOs;
using Expenses.Application.Services;
using Expenses.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Expenses.Infrastructure.Services;

public class ReceiptQueryService : IReceiptQueryService
{
    private readonly AppDbContext _db;

    public ReceiptQueryService(AppDbContext db) { _db = db; }

    public async Task<ReceiptResponse?> GetAsync(Guid id)
    {
        var receipt = await _db.Receipts.AsNoTracking()
            .Include(r => r.Store)
            .ThenInclude(s => s.Category)
            .Include(r => r.Items)
            .ThenInclude(i => i.Product)
            .ThenInclude(p => p.Category)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (receipt == null) return null;

        var items = receipt.Items.Select(i => new ReceiptItemDto(
            i.ProductId,
            i.Product?.Name ?? string.Empty,
            i.Product?.CategoryId ?? receipt.Store?.CategoryId,
            i.Product?.Category?.Name ?? receipt.Store?.Category?.Name,
            i.Quantity,
            i.Price,
            i.Price * i.Quantity
        )).ToList();

        return new ReceiptResponse(
            receipt.Id,
            receipt.PurchaseDateUtc,
            receipt.StoreId,
            receipt.Store?.Name ?? string.Empty,
            receipt.Store?.CategoryId,
            receipt.Store?.Category?.Name,
            receipt.Total,
            items
        );
    }

    public async Task<IReadOnlyList<ReceiptResponse>> ListAsync()
    {
        var receipts = await _db.Receipts.AsNoTracking()
            .Include(r => r.Store)
            .ThenInclude(s => s.Category)
            .OrderByDescending(r => r.PurchaseDateUtc)
            .ToListAsync();

        return receipts.Select(r => new ReceiptResponse(
            r.Id,
            r.PurchaseDateUtc,
            r.StoreId,
            r.Store?.Name ?? string.Empty,
            r.Store?.CategoryId,
            r.Store?.Category?.Name,
            r.Total,
            Array.Empty<ReceiptItemDto>()
        )).ToList();
    }
}
