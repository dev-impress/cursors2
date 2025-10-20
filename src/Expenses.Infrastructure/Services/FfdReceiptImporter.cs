using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Expenses.Domain.Abstractions;
using Expenses.Domain.Entities;
using Expenses.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Expenses.Infrastructure.Services;

public class FfdReceiptImporter : IReceiptImporter
{
    private readonly AppDbContext _db;

    public FfdReceiptImporter(AppDbContext db)
    {
        _db = db;
    }

    public async Task ImportFromFfdJsonAsync(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        // Structure may vary; try common FFD shapes from sample
        var receiptEl = root.TryGetProperty("data", out var data) && data.TryGetProperty("json", out var jsonEl)
            ? jsonEl
            : root;

        var dateTimeStr = receiptEl.TryGetProperty("dateTime", out var dtEl) ? dtEl.GetString() : null;
        var purchaseDateUtc = DateTime.TryParse(dateTimeStr, out var dt) ? DateTime.SpecifyKind(dt, DateTimeKind.Utc) : DateTime.UtcNow;
        var total = receiptEl.TryGetProperty("totalSum", out var totalEl) ? totalEl.GetDecimal() / 100m : 0m;

        // Store
        var userInn = receiptEl.TryGetProperty("userInn", out var innEl) ? innEl.GetString() : null;
        var user = receiptEl.TryGetProperty("user", out var userEl) ? userEl.GetString() : null;
        var retailPlace = receiptEl.TryGetProperty("retailPlace", out var placeEl) ? placeEl.GetString() : null;
        var store = await _db.Stores.FirstOrDefaultAsync(s => s.Inn == userInn && s.Name == user);
        if (store == null)
        {
            store = new Store { Id = Guid.NewGuid(), Name = user ?? "Store", Inn = userInn, Address = retailPlace, CreatedUtc = DateTime.UtcNow };
            _db.Stores.Add(store);
        }

        // Cashier (optional)
        Cashier? cashier = null;
        if (receiptEl.TryGetProperty("operator", out var operatorEl))
        {
            var cashierName = operatorEl.GetString();
            cashier = await _db.Cashiers.FirstOrDefaultAsync(c => c.Name == cashierName);
            if (cashier == null && !string.IsNullOrWhiteSpace(cashierName))
            {
                cashier = new Cashier { Id = Guid.NewGuid(), Name = cashierName };
                _db.Cashiers.Add(cashier);
            }
        }

        var receipt = new Receipt
        {
            Id = Guid.NewGuid(),
            Store = store,
            Cashier = cashier,
            PurchaseDateUtc = purchaseDateUtc,
            Total = total,
            RawJson = json
        };
        _db.Receipts.Add(receipt);

        if (receiptEl.TryGetProperty("items", out var itemsEl) && itemsEl.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in itemsEl.EnumerateArray())
            {
                var name = item.TryGetProperty("name", out var nameEl) ? nameEl.GetString() : "Item";
                var price = item.TryGetProperty("price", out var priceEl) ? priceEl.GetDecimal() / 100m : 0m;
                var quantity = item.TryGetProperty("quantity", out var qtyEl) ? (int)Math.Round(qtyEl.GetDecimal()) : 1;

                var product = await _db.Products.FirstOrDefaultAsync(p => p.Name == name);
                if (product == null)
                {
                    product = new Product { Id = Guid.NewGuid(), Name = name ?? "Item" };
                    _db.Products.Add(product);
                }

                _db.ReceiptItems.Add(new ReceiptItem
                {
                    Id = Guid.NewGuid(),
                    Receipt = receipt,
                    Product = product,
                    Price = price,
                    Quantity = quantity
                });
            }
        }

        await _db.SaveChangesAsync();
    }
}
