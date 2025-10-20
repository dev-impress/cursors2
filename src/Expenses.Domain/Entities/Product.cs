using System;
using System.Collections.Generic;

namespace Expenses.Domain.Entities;

public class Product
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Sku { get; set; }
    public Guid? CategoryId { get; set; }
    public Category? Category { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
