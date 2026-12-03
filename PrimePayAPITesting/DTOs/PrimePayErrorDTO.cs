namespace PrimePayAPITesting.DTOs
{
    // One error shape for callers, built from either PrimePay error format:
    //   { "error": { "code": "duplicate_order", "message": "..." }, "reference": "TXN-..." }
    //   { "success": false, "code": "validation_error", "message": "...", "errors": { "Currency": ["..."] }, "traceId": "..." }
    public record PrimePayErrorDTO(
        string Code,
        string Message,
        Dictionary<string, string[]>? Errors = null,
        string? Reference = null,
        string? TraceId = null);
}
