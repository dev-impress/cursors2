using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Expenses.Application.DTOs;

namespace Expenses.Application.Services;

public interface IReceiptQueryService
{
    Task<IReadOnlyList<ReceiptResponse>> ListAsync();
    Task<ReceiptResponse?> GetAsync(Guid id);
}
