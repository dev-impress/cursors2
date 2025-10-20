using System;

namespace Expenses.Application.DTOs;

public record StoreCreateRequest(string Name, string? Inn, string? Address, Guid? CategoryId);
public record StoreUpdateRequest(string Name, string? Inn, string? Address, Guid? CategoryId);
public record StoreResponse(Guid Id, string Name, string? Inn, string? Address, Guid? CategoryId, string? CategoryName);
