using PrimePayAPITesting.DTOs;

namespace PrimePayAPITesting.Services
{
    public interface ITransfers
    {
        Task<AccountDTO> GetMerchantAccount(string accountCode, CancellationToken cancellation = default);

        Task<WalletDTO> GetWallet(string phone, CancellationToken cancellation = default);

        Task<MobilePaymentDTO> TransferPayment(TransferDTO transfer, CancellationToken cancellation = default);

        Task<MobilePaymentDTO> TransferPaymentToWallet(TransferToWalletDTO transfer, CancellationToken cancellation = default);

        Task<MobilePaymentDTO> GetTransfer(string reference, CancellationToken cancellation = default);
    }
}
