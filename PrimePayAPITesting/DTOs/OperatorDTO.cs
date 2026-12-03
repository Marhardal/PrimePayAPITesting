namespace PrimePayAPITesting.DTOs
{
    public record OperatorDTO(
    string RefId,
    string Name,
    string ShortCode,
    string Logo,
    bool SupportsCollections,
    bool SupportsWithdrawals,
    SupportedCountry SupportedCountry);

    public record SupportedCountry(string Name, string Currency);
}
