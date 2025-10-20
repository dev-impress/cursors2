using System;

namespace Expenses.Application.DTOs;

public record ProductCreateRequest(string Name, string? Sku, Guid? CategoryId);
public record ProductUpdateRequest(string Name, string? Sku, Guid? CategoryId);
public record ProductResponse(Guid Id, string Name, string? Sku, Guid? CategoryId, string? CategoryName);
