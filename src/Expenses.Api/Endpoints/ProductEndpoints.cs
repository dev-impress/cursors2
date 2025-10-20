using Expenses.Application.DTOs;
using Expenses.Application.Services;

namespace Expenses.Api.Endpoints;

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/products").RequireAuthorization();

        group.MapGet("", async (IProductService service) => Results.Ok(await service.ListAsync()));
        group.MapGet("{id:guid}", async (IProductService service, Guid id) =>
        {
            var item = await service.GetAsync(id);
            return item is null ? Results.NotFound() : Results.Ok(item);
        });
        group.MapPost("", async (IProductService service, ProductCreateRequest req) =>
        {
            var created = await service.CreateAsync(req);
            return Results.Created($"/api/products/{created.Id}", created);
        });
        group.MapPut("{id:guid}", async (IProductService service, Guid id, ProductUpdateRequest req) =>
        {
            var updated = await service.UpdateAsync(id, req);
            return updated is null ? Results.NotFound() : Results.Ok(updated);
        });
        group.MapDelete("{id:guid}", async (IProductService service, Guid id) =>
        {
            var ok = await service.DeleteAsync(id);
            return ok ? Results.NoContent() : Results.NotFound();
        });

        return app;
    }
}
