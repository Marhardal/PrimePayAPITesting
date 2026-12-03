using PrimePayAPITesting.DTOs;

namespace PrimePayAPITesting.Services
{
    public interface IMobilePayments
    {
        Task<string> GetMobilePayments(string mobileNumber, string amount, string currency, string provider, string merchantOrderId, CancellationToken cancellation = default);

        Task<List<OperatorDTO>> Operators(string country, CancellationToken cancellation = default);
    }
}
