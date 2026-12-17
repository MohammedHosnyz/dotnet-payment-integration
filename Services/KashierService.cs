using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;

namespace MyFirstMVC.Services;

public class KashierService
{
    private const string TestSessionsEndpoint = "https://test-api.kashier.io/v3/payment/sessions";

    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<KashierService> _logger;

    public KashierService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<KashierService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<string> CreatePaymentSessionAsync(
        decimal amount,
        string orderId,
        string customerEmail,
        string merchantRedirectUrl,
        CancellationToken cancellationToken = default)
    {
        var merchantId = _configuration["Kashier:MerchantId"];
        var apiKey = _configuration["Kashier:ApiKey"];
        var secretKey = _configuration["Kashier:SecretKey"];

        if (string.IsNullOrWhiteSpace(merchantId) ||
            string.IsNullOrWhiteSpace(apiKey) ||
            string.IsNullOrWhiteSpace(secretKey))
        {
            _logger.LogError("Kashier credentials are missing from configuration.");
            throw new InvalidOperationException("Kashier credentials are missing.");
        }

        var requestBody = new
        {
            expireAt = DateTime.UtcNow.AddMinutes(30).ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture),
            maxFailureAttempts = 3,
            amount = amount.ToString("F2", CultureInfo.InvariantCulture),
            currency = "EGP",
            order = orderId,
            merchantId = merchantId,
            merchantRedirect = merchantRedirectUrl,
            display = "en",
            type = "one-time",
            allowedMethods = "card,wallet",
            customer = new
            {
                email = customerEmail,
                reference = customerEmail
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, TestSessionsEndpoint);
        request.Headers.Add("Authorization", secretKey);
        request.Headers.Add("api-key", apiKey);
        request.Content = JsonContent.Create(requestBody);

        _logger.LogInformation("Creating Kashier test payment session for order {OrderId}.", orderId);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError(
                "Kashier API error ({StatusCode}) for order {OrderId}: {ResponseBody}",
                (int)response.StatusCode,
                orderId,
                responseContent);

            throw new InvalidOperationException($"Kashier error ({(int)response.StatusCode}).");
        }

        using var json = JsonDocument.Parse(responseContent);
        if (!json.RootElement.TryGetProperty("sessionUrl", out var sessionUrlProp))
        {
            _logger.LogError("Kashier response for order {OrderId} did not contain sessionUrl.", orderId);
            throw new InvalidOperationException("Kashier response did not contain sessionUrl.");
        }

        return sessionUrlProp.GetString()
            ?? throw new InvalidOperationException("Kashier returned an empty sessionUrl.");
    }
}
