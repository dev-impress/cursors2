using Expenses.Application.Services;

namespace Expenses.Api.Endpoints;

public static class StatsEndpoints
{
    public static IEndpointRouteBuilder MapStatsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/stats").RequireAuthorization();

        group.MapGet("daily", async (IStatsService service, DateTime fromUtc, DateTime toUtc) =>
            Results.Ok(await service.GetDailySpendsAsync(fromUtc, toUtc)));

        group.MapGet("monthly-average", async (IStatsService service, int yearFrom, int yearTo) =>
            Results.Ok(await service.GetMonthlyAverageSpendsAsync(yearFrom, yearTo)));

        group.MapGet("category-share/current-month", async (IStatsService service) =>
            Results.Ok(await service.GetCurrentMonthCategorySharesAsync(DateTime.UtcNow)));

        return app;
    }
}
