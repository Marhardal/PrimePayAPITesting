using PrimePayAPITesting.DTOs;

namespace PrimePayAPITesting.Services
{
    public interface IMobilePayments
    {
        Task<MobilePaymentDTO> GetMobilePayments(MobilePaymentRequestDTO requestDTO, CancellationToken cancellation = default);

        Task<List<OperatorDTO>> Operators(string country, CancellationToken cancellation = default);

        Task<MobilePaymentDTO> GetPayment(string refID, CancellationToken cancellation = default);

        Task<MobilePaymentDTO> GetPaymentByOrderID(string OrderID, CancellationToken cancellation = default);

    }
}
