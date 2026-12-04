using PrimePayAPITesting.DTOs;
using System.Net.Http.Headers;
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
            _secretKey = configuration.GetValue<string>("PrimePay:SecretKey") ?? throw new ArgumentNullException("PrimePay:SecretKey");

            _httpClient = httpClient;
            // Trailing slash so relative paths below are appended rather than replacing the path.
            _httpClient.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        }

        public Task<AccountDTO> GetMerchantAccount(string accountCode, CancellationToken cancellation = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(accountCode);

            return GetAsync<AccountDTO>(
                "v1/transfers/merchant-account/recipient?accountCode=" + Uri.EscapeDataString(accountCode),
                "merchant account",
                cancellation);
        }

        public Task<WalletDTO> GetWallet(string phone, CancellationToken cancellation = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(phone);

            return GetAsync<WalletDTO>(
                "v1/transfers/wallet/recipient?phone=" + Uri.EscapeDataString(phone),
                "wallet recipient",
                cancellation);
        }

        public Task<MobilePaymentDTO> GetTransfer(string reference, CancellationToken cancellation = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(reference);

            return GetAsync<MobilePaymentDTO>(
                "v1/transfers/" + Uri.EscapeDataString(reference),
                "transfer",
                cancellation);
        }

        public Task<MobilePaymentDTO> TransferPayment(TransferDTO transfer, CancellationToken cancellation = default)
        {
            ArgumentNullException.ThrowIfNull(transfer);

            return PostAsync<MobilePaymentDTO>("v1/transfers/merchant-account", transfer, "merchant transfer", cancellation);
        }

        public Task<MobilePaymentDTO> TransferPaymentToWallet(TransferToWalletDTO transfer, CancellationToken cancellation = default)
        {
            ArgumentNullException.ThrowIfNull(transfer);

            return PostAsync<MobilePaymentDTO>("v1/transfers/wallet", transfer, "wallet transfer", cancellation);
        }

        // GETs need no body or Idempotency-Key.
        private async Task<T> GetAsync<T>(string url, string description, CancellationToken cancellation)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _secretKey);

            return await SendAsync<T>(request, description, cancellation);
        }

        private async Task<T> PostAsync<T>(string url, object body, string description, CancellationToken cancellation)
        {
            // Web defaults give PrimePay the camelCase property names it expects.
            var jsonBody = JsonSerializer.Serialize(body, body.GetType(), JsonOptions);

            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(jsonBody, Encoding.UTF8, "application/json")
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _secretKey);
            request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
            request.Headers.Add("Secret-key", _secretKey);

            return await SendAsync<T>(request, description, cancellation);
        }

        private async Task<T> SendAsync<T>(HttpRequestMessage request, string description, CancellationToken cancellation)
        {
            using var response = await _httpClient.SendAsync(request, cancellation);
            var responseBody = await response.Content.ReadAsStringAsync(cancellation);

            if (!response.IsSuccessStatusCode)
            {
                throw new PrimePayApiException(response.StatusCode, responseBody, JsonOptions);
            }

            // Accept either the bare object or one wrapped as { "data": { ... } }.
            using var doc = JsonDocument.Parse(responseBody);
            var payload = doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object
                ? data
                : doc.RootElement;

            return payload.Deserialize<T>(JsonOptions)
                ?? throw new JsonException($"PrimePay returned an empty {description} response: {responseBody}");
        }
    }
}
