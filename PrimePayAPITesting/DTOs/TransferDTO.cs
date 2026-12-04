namespace PrimePayAPITesting.DTOs
{
    public record TransferDTO(
        string AccountCode,
        string AccountName,
        string MerchantName,
        string RecipientType
        );
}
