using PrimePayAPITesting.DTOs;

namespace PrimePayAPITesting.Services
{
    public interface IRefundPayments
    {
        Task<MobilePaymentDTO> RefundPayment(string reference, decimal amount = 0m, string reason = "", CancellationToken cancellation = default);

        Task<MobilePaymentDTO> GetRefund(string reference, CancellationToken cancellation = default);

    }

}
