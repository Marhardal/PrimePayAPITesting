using PrimePayAPITesting.DTOs;

namespace PrimePayAPITesting.Services
{
    public interface IMobilePayments
    {
        Task<string> GetMobilePayments(MobilePaymentRequestDTO requestDTO, CancellationToken cancellation = default);

        Task<List<OperatorDTO>> Operators(string country, CancellationToken cancellation = default);
    }
}
