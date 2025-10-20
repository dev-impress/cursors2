using Expenses.Application.DTOs;
using Expenses.Application.Services;

namespace Expenses.Api.Endpoints;

public static class StoreEndpoints
{
    public static IEndpointRouteBuilder MapStoreEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/stores").RequireAuthorization();

        group.MapGet("", async (IStoreService service) => Results.Ok(await service.ListAsync()));
        group.MapGet("{id:guid}", async (IStoreService service, Guid id) =>
        {
            var item = await service.GetAsync(id);
            return item is null ? Results.NotFound() : Results.Ok(item);
        });
        group.MapPost("", async (IStoreService service, StoreCreateRequest req) =>
        {
            var created = await service.CreateAsync(req);
            return Results.Created($"/api/stores/{created.Id}", created);
        });
        group.MapPut("{id:guid}", async (IStoreService service, Guid id, StoreUpdateRequest req) =>
        {
            var updated = await service.UpdateAsync(id, req);
            return updated is null ? Results.NotFound() : Results.Ok(updated);
        });
        group.MapDelete("{id:guid}", async (IStoreService service, Guid id) =>
        {
            var ok = await service.DeleteAsync(id);
            return ok ? Results.NoContent() : Results.NotFound();
        });

        return app;
    }
}
