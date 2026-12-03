namespace PrimePayAPITesting.DTOs
{
    public record MobilePaymentDTO(
    string Reference,
    string Status,
    decimal Amount,
    string Currency,
    string MerchantOrderId,
    string? FailureCode,
    DateTimeOffset CreatedAt,
    string? SubMerchantAccountCode,
    string? SubMerchantName,
    decimal? AggregatorFee,
    decimal? Fee,
    DateTimeOffset? CompletedAt
    //string? SubMerchantAccountCode,
    //string? subMerchantName,
    //string? aggregatorFee
    );

    public record MobilePaymentRequestDTO(
    decimal Amount,
    string Currency,
    string CustomerPhone,
    string Provider,
    string MerchantOrderId,
    string? Description = null,
    string? Email = null,
    string? FirstName = null,
    string? LastName = null,
    string? CallbackUrl = null,
    Dictionary<string, string>? Metadata = null);

    public record refundableDTO
    {
        List<MobilePaymentDTO> data { get; init; } = new();

        decimal refundable = 0m;
    }
}
