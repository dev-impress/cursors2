using Expenses.Application.DTOs;
using Expenses.Application.Services;
using Expenses.Domain.Entities;
using Microsoft.AspNetCore.Authorization;

namespace Expenses.Api.Endpoints;

public static class CategoryEndpoints
{
    public static IEndpointRouteBuilder MapCategoryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/categories").RequireAuthorization();

        group.MapGet("", async (ICategoryService service, CategoryType? type) =>
        {
            var items = await service.ListAsync(type);
            return Results.Ok(items);
        });

        group.MapGet("{id:guid}", async (ICategoryService service, Guid id) =>
        {
            var item = await service.GetAsync(id);
            return item is null ? Results.NotFound() : Results.Ok(item);
        });

        group.MapPost("", async (ICategoryService service, CategoryCreateRequest req) =>
        {
            var created = await service.CreateAsync(req);
            return Results.Created($"/api/categories/{created.Id}", created);
        });

        group.MapPut("{id:guid}", async (ICategoryService service, Guid id, CategoryUpdateRequest req) =>
        {
            var updated = await service.UpdateAsync(id, req);
            return updated is null ? Results.NotFound() : Results.Ok(updated);
        });

        group.MapDelete("{id:guid}", async (ICategoryService service, Guid id) =>
        {
            var ok = await service.DeleteAsync(id);
            return ok ? Results.NoContent() : Results.NotFound();
        });

        return app;
    }
}
