using Microsoft.Extensions.Caching.Memory;
using System.Text.Json;

namespace TechMove1.Services
{
    public class CurrencyService : ICurrencyService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<CurrencyService> _logger;
        private readonly IMemoryCache _cache;
        private const string CACHE_KEY = "USD_ZAR_RATE";
        private const int CACHE_DURATION_MINUTES = 60;
        private const string API_KEY = "2acaee13615996932facacba"; // Your API Key

        public CurrencyService(HttpClient httpClient, ILogger<CurrencyService> logger, IMemoryCache cache)
        {
            _httpClient = httpClient;
            _logger = logger;
            _cache = cache;
        }

        public async Task<decimal> GetUsdToZarRate()
        {
            // Check cache first
            if (_cache.TryGetValue(CACHE_KEY, out decimal cachedRate))
            {
                _logger.LogInformation($"Using cached exchange rate: {cachedRate}");
                return cachedRate;
            }

            try
            {
                // Using multiple API endpoints for redundancy
                decimal rate = 0;

                // Try primary API with your key (CurrencyAPI.com or similar)
                try
                {
                    // Using ExchangeRate-API (free tier)
                    var response = await _httpClient.GetAsync("https://api.exchangerate-api.com/v4/latest/USD");
                    response.EnsureSuccessStatusCode();
                    var json = await response.Content.ReadAsStringAsync();
                    var exchangeData = JsonSerializer.Deserialize<ExchangeRateResponse>(json);

                    if (exchangeData != null && exchangeData.Rates.ContainsKey("ZAR"))
                    {
                        rate = exchangeData.Rates["ZAR"];
                        _logger.LogInformation($"Successfully fetched USD/ZAR rate from ExchangeRate-API: {rate}");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Primary API failed, trying fallback...");
                }

                // If primary failed, try fallback API
                if (rate == 0)
                {
                    try
                    {
                        // Fallback to Frankfurter API (no key required)
                        var response = await _httpClient.GetAsync("https://api.frankfurter.app/latest?from=USD&to=ZAR");
                        response.EnsureSuccessStatusCode();
                        var json = await response.Content.ReadAsStringAsync();
                        using var document = JsonDocument.Parse(json);
                        var root = document.RootElement;
                        if (root.TryGetProperty("rates", out var rates) && rates.TryGetProperty("ZAR", out var zarRate))
                        {
                            rate = zarRate.GetDecimal();
                            _logger.LogInformation($"Successfully fetched USD/ZAR rate from Frankfurter API: {rate}");
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Fallback API failed, using hardcoded rate.");
                    }
                }

                // If both APIs fail, use fallback rate
                if (rate == 0)
                {
                    rate = 19.50m;
                    _logger.LogWarning($"Using fallback exchange rate: {rate}");
                }

                // Cache the rate
                _cache.Set(CACHE_KEY, rate, TimeSpan.FromMinutes(CACHE_DURATION_MINUTES));
                return rate;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching exchange rate");
                return 19.50m; // Fallback rate
            }
        }

        public async Task<decimal> ConvertUsdToZar(decimal usdAmount)
        {
            var rate = await GetUsdToZarRate();
            return usdAmount * rate;
        }
    }

    public class ExchangeRateResponse
    {
        public string Base { get; set; } = string.Empty;
        public Dictionary<string, decimal> Rates { get; set; } = new();
        public DateTime Date { get; set; }
    }
}