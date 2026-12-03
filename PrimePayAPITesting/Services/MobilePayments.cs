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
            var url = string.Concat(_baseUrl, "/mobile-money/operators");

            var body = new
            {
                country
            };

            var jsonBody = JsonSerializer.Serialize(body);

            var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(jsonBody, Encoding.UTF8, "application/json")
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _secretKey);
            var response = await _httpClient.SendAsync(request, CancellationToken.None);
            var responseBody = await response.Content.ReadAsStringAsync();
            var operators = JsonSerializer.Deserialize<List<OperatorDTO>>(responseBody);
            return operators ?? new List<OperatorDTO>();
        }
    }
}
