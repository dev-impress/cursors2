using Expenses.Application.Services;

namespace Expenses.Api.Endpoints;

public static class ReceiptEndpoints
{
    public static IEndpointRouteBuilder MapReceiptEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/receipts").RequireAuthorization();

        group.MapGet("", async (IReceiptQueryService service) => Results.Ok(await service.ListAsync()));
        group.MapGet("{id:guid}", async (IReceiptQueryService service, Guid id) =>
        {
            var item = await service.GetAsync(id);
            return item is null ? Results.NotFound() : Results.Ok(item);
        });

        return app;
    }
}
