using PrimePayAPITesting.DTOs;

namespace PrimePayAPITesting.Services
{
    public interface ITransfers
    {
        Task<TransferDTO> GetMerchantAccount(string accountCode, CancellationToken cancellation = default);

        Task<WalletDTO> GetWallet(string phone, CancellationToken cancellation = default);
    
    }
}
