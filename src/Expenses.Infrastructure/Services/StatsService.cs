using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Expenses.Application.DTOs;
using Expenses.Application.Services;
using Expenses.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Expenses.Infrastructure.Services;

public class StatsService : IStatsService
{
    private readonly AppDbContext _db;

    public StatsService(AppDbContext db) { _db = db; }

    public async Task<IReadOnlyList<DailySpendPoint>> GetDailySpendsAsync(DateTime fromUtc, DateTime toUtc)
    {
        var points = await _db.Receipts.AsNoTracking()
            .Where(r => r.PurchaseDateUtc >= fromUtc && r.PurchaseDateUtc <= toUtc)
            .GroupBy(r => r.PurchaseDateUtc.Date)
            .Select(g => new DailySpendPoint(g.Key, g.Sum(r => r.Total)))
            .OrderBy(p => p.Date)
            .ToListAsync();
        return points;
    }

    public async Task<IReadOnlyList<MonthlyAverageSpendPoint>> GetMonthlyAverageSpendsAsync(int yearFrom, int yearTo)
    {
        var receipts = await _db.Receipts.AsNoTracking()
            .Where(r => r.PurchaseDateUtc.Year >= yearFrom && r.PurchaseDateUtc.Year <= yearTo)
            .ToListAsync();

        var groups = receipts
            .GroupBy(r => new { r.PurchaseDateUtc.Year, r.PurchaseDateUtc.Month })
            .Select(g => new MonthlyAverageSpendPoint(
                g.Key.Year,
                g.Key.Month,
                g.Sum(x => x.Total) / DateTime.DaysInMonth(g.Key.Year, g.Key.Month)
            ))
            .OrderBy(p => p.Year).ThenBy(p => p.Month)
            .ToList();
        return groups;
    }

    public async Task<IReadOnlyList<CategorySharePoint>> GetCurrentMonthCategorySharesAsync(DateTime utcNow)
    {
        var year = utcNow.Year;
        var month = utcNow.Month;
        var start = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = start.AddMonths(1).AddTicks(-1);

        var data = await _db.Receipts.AsNoTracking()
            .Where(r => r.PurchaseDateUtc >= start && r.PurchaseDateUtc <= end)
            .Include(r => r.Store).ThenInclude(s => s.Category)
            .Include(r => r.Items).ThenInclude(i => i.Product).ThenInclude(p => p.Category)
            .ToListAsync();

        var totalsByCategory = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        foreach (var receipt in data)
        {
            foreach (var item in receipt.Items)
            {
                var catName = item.Product?.Category?.Name ?? receipt.Store?.Category?.Name ?? "Uncategorized";
                var sum = item.Price * item.Quantity;
                totalsByCategory[catName] = totalsByCategory.TryGetValue(catName, out var old) ? old + sum : sum;
            }
        }
        var total = totalsByCategory.Values.Sum();
        if (total == 0) return Array.Empty<CategorySharePoint>();
        return totalsByCategory.Select(kv => new CategorySharePoint(kv.Key, Math.Round(kv.Value / total * 100m, 2))).ToList();
    }
}
