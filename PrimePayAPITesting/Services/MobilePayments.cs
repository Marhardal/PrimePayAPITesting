using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace PrimePayAPITesting.Services
{
    public class MobilePayments : IMobilePayments
    {
        private readonly HttpClient _httpClient;

        private readonly string _baseUrl;

        private readonly string _apiKey;

        private readonly IConfiguration _configuration;
        public MobilePayments(IConfiguration configuration)
        {
            _configuration = configuration;
            _baseUrl = _configuration.GetValue<string>("PrimePay:BaseUrl")?? throw new ArgumentNullException("PrimePay:BaseUrl");
            _apiKey = _configuration.GetValue<string>("PrimePay:ApiKey")?? throw new ArgumentNullException("PrimePay:ApiKey");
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
    }
}
