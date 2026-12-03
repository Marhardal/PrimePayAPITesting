using PrimePayAPITesting.DTOs;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace PrimePayAPITesting.Services
{
    public class RefundPayments : IRefundPayments
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };


        private readonly HttpClient _httpClient;

        private readonly string _apiKey;

        private readonly string _secretKey;

        // HttpClient is supplied by IHttpClientFactory (see AddHttpClient in Program.cs),
        // so connections are pooled and DNS changes are picked up.
        public RefundPayments(HttpClient httpClient, IConfiguration configuration)
        {
            var baseUrl = configuration.GetValue<string>("PrimePay:BaseUrl") ?? throw new ArgumentNullException("PrimePay:BaseUrl");
            _apiKey = configuration.GetValue<string>("PrimePay:ApiKey") ?? throw new ArgumentNullException("PrimePay:ApiKey");
            _secretKey = configuration.GetValue<string>("PrimePay:SecretKey") ?? throw new ArgumentNullException("PrimePay:SecretKey");

            _httpClient = httpClient;
            // Trailing slash so relative paths below are appended rather than replacing the path.
            _httpClient.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        }

        public async Task<MobilePaymentDTO> GetRefund(string reference, CancellationToken cancellation = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(reference);

            // The reference goes in the path; GETs need no body or Idempotency-Key.
            //string 
            using var request = new HttpRequestMessage(HttpMethod.Get, "v1/refunds/" + Uri.EscapeDataString(reference));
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

        public async Task<refundableDTO> GetRefundable(string reference, CancellationToken cancellation = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(reference);

            // The reference goes in the path; GETs need no body or Idempotency-Key.
            //string 
            using var request = new HttpRequestMessage(HttpMethod.Get, "v1/payments/" + Uri.EscapeDataString(reference) + "/refunds");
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

            return payload.Deserialize<refundableDTO>(JsonOptions)
                ?? throw new JsonException($"PrimePay returned an empty mobile payment response: {responseBody}");

        }

        public async Task<MobilePaymentDTO> RefundPayment(string reference, decimal amount = 0, string reason = "", CancellationToken cancellation = default)
        {
            var jsonBody = JsonSerializer.Serialize(new { amount, reason });

            string url =$"/v1/payments/{reference}/refunds";

            //var jsonBody = JsonSerializer.Serialize(requestDTO, JsonOptions);
            using var request = new HttpRequestMessage(HttpMethod.Post, url)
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
    }
}
