namespace PrimePayAPITesting.DTOs
{
    public record AccountDTO(
        string AccountCode,
        string AccountName,
        string MerchantName,
        string RecipientType
        );

    public record WalletDTO(
        string Phone,
        string Name,
        bool CanReceive
        );

    public record TransferDTO(
        string Amount,
        string Currency,
        string AccountCode,
        string? Description
        );

    public record TransferToWalletDTO(
        string Amount,
        string Currency,
        string Phone,
        string? Description
        );
}
