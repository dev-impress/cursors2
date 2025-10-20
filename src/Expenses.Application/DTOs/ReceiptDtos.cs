using System;
using System.Collections.Generic;

namespace Expenses.Application.DTOs;

public record ReceiptItemDto(Guid ProductId, string ProductName, Guid? CategoryId, string? CategoryName, int Quantity, decimal Price, decimal Sum);
public record ReceiptResponse(Guid Id, DateTime PurchaseDateUtc, Guid StoreId, string StoreName, Guid? StoreCategoryId, string? StoreCategoryName, decimal Total, IReadOnlyList<ReceiptItemDto> Items);
