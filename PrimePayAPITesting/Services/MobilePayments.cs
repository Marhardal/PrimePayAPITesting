using PrimePayAPITesting.DTOs;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PrimePayAPITesting.Services
{
    public class MobilePayments : IMobilePayments
    {
        // camelCase, case-insensitive reads, and optional request fields left out when null.
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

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

        public async Task<MobilePaymentDTO> GetMobilePayments(MobilePaymentRequestDTO requestDTO, CancellationToken cancellation = default)
        {
            var jsonBody = JsonSerializer.Serialize(requestDTO, JsonOptions);
            using var request = new HttpRequestMessage(HttpMethod.Post, "v1/payments/mobile-money")
            {
                Content = new StringContent(jsonBody, Encoding.UTF8, "application/json") // sets Content-Type
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _secretKey);
            request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
            request.Headers.Add("Secret-key", _secretKey);

            using var response = await _httpClient.SendAsync(request, cancellation);
            var responseBody = await response.Content.ReadAsStringAsync(cancellation);

            if (!response.IsSuccessStatusCode)
            {
                throw new PrimePayApiException(response.StatusCode, responseBody, JsonOptions);
            }

            // Accept either the bare payment object or one wrapped as { "data": { ... } }.
            using var doc = JsonDocument.Parse(responseBody);
            var payload = doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object
                ? data
                : doc.RootElement;

            return payload.Deserialize<MobilePaymentDTO>(JsonOptions)
                ?? throw new JsonException($"PrimePay returned an empty mobile payment response: {responseBody}");
        }

        public async Task<MobilePaymentDTO> GetPayment(string refID, CancellationToken cancellation = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(refID);

            // The reference goes in the path; GETs need no body or Idempotency-Key.
            using var request = new HttpRequestMessage(HttpMethod.Get, "v1/payments/" + Uri.EscapeDataString(refID));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _secretKey);

            using var response = await _httpClient.SendAsync(request, cancellation);
            var responseBody = await response.Content.ReadAsStringAsync(cancellation);

            if (!response.IsSuccessStatusCode)
            {
                throw new PrimePayApiException(response.StatusCode, responseBody, JsonOptions);
            }

            // Accept either the bare payment object or one wrapped as { "data": { ... } }.
            using var doc = JsonDocument.Parse(responseBody);
            var payload = doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object
                ? data
                : doc.RootElement;

            return payload.Deserialize<MobilePaymentDTO>(JsonOptions)
                ?? throw new JsonException($"PrimePay returned an empty mobile payment response: {responseBody}");
        }

        public async Task<MobilePaymentDTO> GetPaymentByOrderID(string OrderID, CancellationToken cancellation = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(OrderID);

            // The reference goes in the path; GETs need no body or Idempotency-Key.
            using var request = new HttpRequestMessage(HttpMethod.Get, "v1/payments/" + Uri.EscapeDataString(OrderID)){
                Content = new StringContent(OrderID, Encoding.UTF8, "application/json")
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _secretKey);

            using var response = await _httpClient.SendAsync(request, cancellation);
            var responseBody = await response.Content.ReadAsStringAsync(cancellation);

            if (!response.IsSuccessStatusCode)
            {
                throw new PrimePayApiException(response.StatusCode, responseBody, JsonOptions);
            }

            // Accept either the bare payment object or one wrapped as { "data": { ... } }.
            using var doc = JsonDocument.Parse(responseBody);
            var payload = doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object
                ? data
                : doc.RootElement;

            return payload.Deserialize<MobilePaymentDTO>(JsonOptions)
                ?? throw new JsonException($"PrimePay returned an empty mobile payment response: {responseBody}");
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
                throw new PrimePayApiException(response.StatusCode, errorBody, JsonOptions);
            }

            // PrimePay wraps the list: { "data": [ ... ] }
            var result = await response.Content.ReadFromJsonAsync<ApiResponse<List<OperatorDTO>>>(JsonOptions, cancellation);
            return result?.Data ?? new List<OperatorDTO>();
        }
    }
}
