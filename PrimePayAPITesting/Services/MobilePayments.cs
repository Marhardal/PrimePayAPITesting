using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using PrimePayAPITesting.DTOs;

namespace PrimePayAPITesting.Services
{
    public class MobilePayments : IMobilePayments
    {
        private readonly HttpClient _httpClient;

        private readonly string _baseUrl;

        private readonly string _apiKey;

        private readonly string _secretKey;

        private readonly IConfiguration _configuration;

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        public MobilePayments(IConfiguration configuration)
        {
            _configuration = configuration;
            _baseUrl = _configuration.GetValue<string>("PrimePay:BaseUrl")?? throw new ArgumentNullException("PrimePay:BaseUrl");
            _apiKey = _configuration.GetValue<string>("PrimePay:ApiKey")?? throw new ArgumentNullException("PrimePay:ApiKey");
            _secretKey = _configuration.GetValue<string>("PrimePay:SecretKey") ?? throw new ArgumentNullException("PrimePay:SecretKey");
            
            _httpClient = new HttpClient();
        }
        public async Task<string> GetMobilePayments(string mobileNumber, string amount, string currency, string provider, string merchantOrderId, CancellationToken cancellation = default)
        {
            var url = string.Concat(_baseUrl, "/v1/payments/mobile-money");
            var requestBody = new
            {
                mobileNumber,
                amount,
                currency,
                provider,
                merchantOrderId
            };
            var jsonBody = JsonSerializer.Serialize(requestBody);
            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(jsonBody, Encoding.UTF8, "application/json") // sets Content-Type
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
            request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            var response = await _httpClient.SendAsync(request, cancellation);
            return await response.Content.ReadAsStringAsync();
        }

        public async Task<List<OperatorDTO>> Operators(string country)
        {
            // GET requests shouldn't carry a body; send the filter as a query string.
            var url = string.Concat(_baseUrl, "/mobile-money/operators?country=", Uri.EscapeDataString(country));

            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _secretKey);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            using var response = await _httpClient.SendAsync(request, CancellationToken.None);
            var responseBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"PrimePay operators request failed ({(int)response.StatusCode} {response.StatusCode}): {responseBody}",
                    null,
                    response.StatusCode);
            }

            using var doc = JsonDocument.Parse(responseBody);
            var root = doc.RootElement;

            // The API may return a bare array or wrap it in an envelope like { "data": [...] }.
            JsonElement list = root;
            if (root.ValueKind == JsonValueKind.Object)
            {
                list = default;
                foreach (var prop in root.EnumerateObject())
                {
                    if (prop.Value.ValueKind == JsonValueKind.Array)
                    {
                        list = prop.Value;
                        break;
                    }
                }
                if (list.ValueKind != JsonValueKind.Array)
                {
                    throw new JsonException($"Unexpected operators response shape: {responseBody}");
                }
            }

            var operators = list.Deserialize<List<OperatorDTO>>(JsonOptions);
            return operators ?? new List<OperatorDTO>();
        }
    }
}
