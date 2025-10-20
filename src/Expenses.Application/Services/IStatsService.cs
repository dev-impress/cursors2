using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Expenses.Application.DTOs;

namespace Expenses.Application.Services;

public interface IStatsService
{
    Task<IReadOnlyList<DailySpendPoint>> GetDailySpendsAsync(DateTime fromUtc, DateTime toUtc);
    Task<IReadOnlyList<MonthlyAverageSpendPoint>> GetMonthlyAverageSpendsAsync(int yearFrom, int yearTo);
    Task<IReadOnlyList<CategorySharePoint>> GetCurrentMonthCategorySharesAsync(DateTime utcNow);
}
