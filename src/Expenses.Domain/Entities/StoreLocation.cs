using System;

namespace Expenses.Domain.Entities;

public class StoreLocation
{
    public Guid Id { get; set; }
    public Guid StoreId { get; set; }
    public Store? Store { get; set; }
    public string Name { get; set; } = string.Empty; // e.g., specific outlet name
    public string? Address { get; set; }
    public Guid? CashierId { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
