using System;
using System.Collections.Generic;

namespace Expenses.Application.DTOs;

public record DailySpendPoint(DateTime Date, decimal Total);
public record MonthlyAverageSpendPoint(int Year, int Month, decimal AveragePerDay);
public record CategorySharePoint(string CategoryName, decimal Percentage);
