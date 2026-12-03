using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using PrimePayAPITesting.DTOs;

namespace PrimePayAPITesting.Services
{
    public class MobilePayments : IMobilePayments
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        private readonly HttpClient _httpClient;

        private readonly string _apiKey;

        private readonly string _secretKey;

        // HttpClient is supplied by IHttpClientFactory (see AddHttpClient in Program.cs),
        // so connections are pooled and DNS changes are picked up.
        public MobilePayments(HttpClient httpClient, IConfiguration configuration)
        {
            var baseUrl = configuration.GetValue<string>("PrimePay:BaseUrl") ?? throw new ArgumentNullException("PrimePay:BaseUrl");
            _apiKey = configuration.GetValue<string>("PrimePay:ApiKey") ?? throw new ArgumentNullException("PrimePay:ApiKey");
            _secretKey = configuration.GetValue<string>("PrimePay:SecretKey") ?? throw new ArgumentNullException("PrimePay:SecretKey");

            _httpClient = httpClient;
            // Trailing slash so relative paths below are appended rather than replacing the path.
            _httpClient.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        }

        public async Task<string> GetMobilePayments(string mobileNumber, string amount, string currency, string provider, string merchantOrderId, CancellationToken cancellation = default)
        {
            var requestBody = new
            {
                mobileNumber,
                amount,
                currency,
                provider,
                merchantOrderId
            };
            var jsonBody = JsonSerializer.Serialize(requestBody);
            using var request = new HttpRequestMessage(HttpMethod.Post, "v1/payments/mobile-money")
            {
                Content = new StringContent(jsonBody, Encoding.UTF8, "application/json") // sets Content-Type
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
            request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());

            using var response = await _httpClient.SendAsync(request, cancellation);
            return await response.Content.ReadAsStringAsync(cancellation);
        }

        public async Task<List<OperatorDTO>> Operators(string country, CancellationToken cancellation = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(country);

            // GET requests shouldn't carry a body; send the filter as a query string.
            using var request = new HttpRequestMessage(HttpMethod.Get, "mobile-money/operators?country=" + Uri.EscapeDataString(country));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _secretKey);

            using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellation);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellation);
                throw new HttpRequestException(
                    $"PrimePay operators request failed ({(int)response.StatusCode} {response.StatusCode}): {errorBody}",
                    null,
                    response.StatusCode);
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellation);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellation);

            var list = FindOperatorArray(doc.RootElement)
                ?? throw new JsonException($"Unexpected operators response shape: {doc.RootElement.GetRawText()}");

            return list.Deserialize<List<OperatorDTO>>(JsonOptions) ?? new List<OperatorDTO>();
        }

        // TODO: once the real PrimePay response shape is confirmed, replace this with a typed
        // envelope (e.g. record ApiResponse<T>(T Data)) and ReadFromJsonAsync.
        private static JsonElement? FindOperatorArray(JsonElement root)
        {
            if (root.ValueKind == JsonValueKind.Array)
            {
                return root;
            }

            if (root.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in root.EnumerateObject())
                {
                    if (prop.Value.ValueKind == JsonValueKind.Array)
                    {
                        return prop.Value;
                    }
                }
            }

            return null;
        }
    }
}
