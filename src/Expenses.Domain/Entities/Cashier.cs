using System;

namespace Expenses.Domain.Entities;

public class Cashier
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Inn { get; set; }
}
