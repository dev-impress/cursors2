using System.Threading.Tasks;

namespace Expenses.Domain.Abstractions;

public interface IReceiptImporter
{
    Task ImportFromFfdJsonAsync(string json);
}
