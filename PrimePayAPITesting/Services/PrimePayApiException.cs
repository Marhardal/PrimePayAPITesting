using System.Net;
using System.Text.Json;
using PrimePayAPITesting.DTOs;

namespace PrimePayAPITesting.Services
{
    // Thrown when PrimePay answers with a non-success status. Carries the status code
    // and the error, normalized into PrimePayErrorDTO, so endpoints can pass them back.
    public class PrimePayApiException : HttpRequestException
    {
        public PrimePayErrorDTO Error { get; }

        public string RawBody { get; }

        public PrimePayApiException(HttpStatusCode statusCode, string rawBody, JsonSerializerOptions jsonOptions)
            : base($"PrimePay request failed ({(int)statusCode} {statusCode}): {rawBody}", null, statusCode)
        {
            RawBody = rawBody;
            Error = Parse(rawBody, jsonOptions)
                ?? new PrimePayErrorDTO("primepay_error", string.IsNullOrWhiteSpace(rawBody) ? statusCode.ToString() : rawBody);
        }

        private static PrimePayErrorDTO? Parse(string rawBody, JsonSerializerOptions jsonOptions)
        {
            try
            {
                using var doc = JsonDocument.Parse(rawBody);
                var root = doc.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                {
                    return null;
                }

                // Shape 1: details nested under "error". Shape 2: details at the top level.
                var details = root.TryGetProperty("error", out var nested) && nested.ValueKind == JsonValueKind.Object
                    ? nested
                    : root;

                var code = GetString(details, "code");
                var message = GetString(details, "message");
                if (code is null && message is null)
                {
                    return null;
                }

                Dictionary<string, string[]>? errors = null;
                if ((details.TryGetProperty("errors", out var errorsElement) || root.TryGetProperty("errors", out errorsElement))
                    && errorsElement.ValueKind == JsonValueKind.Object)
                {
                    errors = errorsElement.Deserialize<Dictionary<string, string[]>>(jsonOptions);
                }

                return new PrimePayErrorDTO(
                    code ?? "primepay_error",
                    message ?? code!,
                    errors,
                    GetString(root, "reference") ?? GetString(details, "reference"),
                    GetString(root, "traceId") ?? GetString(details, "traceId"));
            }
            catch (JsonException)
            {
                // Not JSON (e.g. an HTML gateway error page); falls back to RawBody.
                return null;
            }
        }

        private static string? GetString(JsonElement element, string name) =>
            element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
    }
}
