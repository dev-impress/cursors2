using Expenses.Domain.Abstractions;
using Microsoft.AspNetCore.Authorization;

namespace Expenses.Api.Endpoints;

public static class ImportEndpoints
{
    public static IEndpointRouteBuilder MapImportEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/import").RequireAuthorization();

        group.MapPost("receipt/ffd-json", async (IReceiptImporter importer, HttpRequest request) =>
        {
            using var reader = new StreamReader(request.Body);
            var json = await reader.ReadToEndAsync();
            if (string.IsNullOrWhiteSpace(json)) return Results.BadRequest("Empty body");
            await importer.ImportFromFfdJsonAsync(json);
            return Results.Accepted();
        });

        return app;
    }
}
