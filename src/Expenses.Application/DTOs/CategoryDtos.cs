using System;
using Expenses.Domain.Entities;

namespace Expenses.Application.DTOs;

public record CategoryCreateRequest(string Name, CategoryType Type);
public record CategoryUpdateRequest(string Name);
public record CategoryResponse(Guid Id, string Name, CategoryType Type);
