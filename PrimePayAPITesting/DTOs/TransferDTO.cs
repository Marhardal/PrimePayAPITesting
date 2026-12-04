namespace PrimePayAPITesting.DTOs
{
    public record TransferDTO(
        string AccountCode,
        string AccountName,
        string MerchantName,
        string RecipientType
        );

    public record WalletDTO(
        string phone,
        string name,
        string canReceive
        );
}
