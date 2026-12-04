using PrimePayAPITesting.DTOs;
using System.Net.Http.Headers;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Text.Json;

namespace PrimePayAPITesting.Services
{
    public class Transfers : ITransfers
    {
        private readonly HttpClient _httpClient;
        private readonly string _secretKey;

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        public Transfers(HttpClient httpClient, IConfiguration configuration)
        {
            var baseUrl = configuration.GetValue<string>("PrimePay:BaseUrl") ?? throw new ArgumentNullException("PrimePay:BaseUrl");
            //_apiKey = configuration.GetValue<string>("PrimePay:ApiKey") ?? throw new ArgumentNullException("PrimePay:ApiKey");
            _secretKey = configuration.GetValue<string>("PrimePay:SecretKey") ?? throw new ArgumentNullException("PrimePay:SecretKey");

            _httpClient = httpClient;
            // Trailing slash so relative paths below are appended rather than replacing the path.
            _httpClient.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        }

        public async Task<AccountDTO> GetMerchantAccount(string accountCode, CancellationToken cancellation = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(accountCode);

            // The account code goes in the query string; GETs need no body or Idempotency-Key.
            using var request = new HttpRequestMessage(HttpMethod.Get, "v1/transfers/merchant-account/recipient?accountCode=" + Uri.EscapeDataString(accountCode));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _secretKey);

            using var response = await _httpClient.SendAsync(request, cancellation);
            var responseBody = await response.Content.ReadAsStringAsync(cancellation);

            if (!response.IsSuccessStatusCode)
            {
                throw new PrimePayApiException(response.StatusCode, responseBody, JsonOptions);
            }

            // Accept either the bare account object or one wrapped as { "data": { ... } }.
            using var doc = JsonDocument.Parse(responseBody);
            var payload = doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object
                ? data
                : doc.RootElement;

            return payload.Deserialize<AccountDTO>(JsonOptions)
                ?? throw new JsonException($"PrimePay returned an empty merchant account response: {responseBody}");
        }

        public async Task<WalletDTO> GetWallet(string phone, CancellationToken cancellation = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(phone);

            // The phone number goes in the query string; GETs need no body or Idempotency-Key.
            using var request = new HttpRequestMessage(HttpMethod.Get, "v1/transfers/wallet/recipient?phone=" + Uri.EscapeDataString(phone));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _secretKey);

            using var response = await _httpClient.SendAsync(request, cancellation);
            var responseBody = await response.Content.ReadAsStringAsync(cancellation);

            if (!response.IsSuccessStatusCode)
            {
                throw new PrimePayApiException(response.StatusCode, responseBody, JsonOptions);
            }

            // Accept either the bare wallet object or one wrapped as { "data": { ... } }.
            using var doc = JsonDocument.Parse(responseBody);
            var payload = doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object
                ? data
                : doc.RootElement;

            return payload.Deserialize<WalletDTO>(JsonOptions)
                ?? throw new JsonException($"PrimePay returned an empty wallet recipient response: {responseBody}");
        }

        public async Task<MobilePaymentDTO> TransferPayment(TransferDTO transfer, CancellationToken cancellation = default)
        {
            var jsonBody = JsonSerializer.Serialize(transfer);

            string url = $"v1/transfers/merchant-account";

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
