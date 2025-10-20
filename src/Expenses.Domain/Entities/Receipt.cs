using System;
using System.Collections.Generic;

namespace Expenses.Domain.Entities;

public class Receipt
{
    public Guid Id { get; set; }
    public DateTime PurchaseDateUtc { get; set; }
    public Guid StoreId { get; set; }
    public Store? Store { get; set; }
    public Guid? StoreLocationId { get; set; }
    public StoreLocation? StoreLocation { get; set; }
    public Guid? CashierId { get; set; }
    public Cashier? Cashier { get; set; }
    public string RawJson { get; set; } = string.Empty; // original FFD JSON

    public decimal Total { get; set; }

    public List<ReceiptItem> Items { get; set; } = new();
}
