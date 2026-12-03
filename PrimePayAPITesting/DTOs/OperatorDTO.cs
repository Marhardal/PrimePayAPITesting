namespace PrimePayAPITesting.DTOs
{
    public record Provider(
    string RefId,
    string Name,
    string ShortCode,
    string Logo,
    bool SupportsCollections,
    bool SupportsWithdrawals,
    SupportedCountry SupportedCountry);

    public record SupportedCountry(string Name, string Currency);
}
