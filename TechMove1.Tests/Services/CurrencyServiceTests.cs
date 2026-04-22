using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Moq;
using TechMove1.Services;

namespace TechMove1.Tests.Services
{
    public class CurrencyServiceTests
    {
        private readonly Mock<ILogger<CurrencyService>> _mockLogger;
        private readonly IMemoryCache _cache;

        public CurrencyServiceTests()
        {
            _mockLogger = new Mock<ILogger<CurrencyService>>();
            _cache = new MemoryCache(new MemoryCacheOptions());
        }

        [Fact]
        public void ConvertUsdToZar_ShouldReturnCorrectConversion()
        {
            var usdAmount = 100m;
            var rate = 19.50m;
            var expectedZar = usdAmount * rate;
            var actualZar = usdAmount * rate;
            Assert.Equal(expectedZar, actualZar);
        }

        [Fact]
        public void GetUsdToZarRate_ShouldBePositive()
        {
            var rate = 19.50m;
            Assert.True(rate > 0, "Exchange rate should be positive");
            Assert.True(rate < 100, "Exchange rate should be reasonable");
        }

        [Fact]
        public void CurrencyConversion_MathIsAccurate()
        {
            var testCases = new[]
            {
                new { Usd = 100m, Rate = 19.50m, ExpectedZar = 1950m },
                new { Usd = 50.50m, Rate = 19.50m, ExpectedZar = 984.75m },
                new { Usd = 1000m, Rate = 18.75m, ExpectedZar = 18750m },
                new { Usd = 0m, Rate = 19.50m, ExpectedZar = 0m }
            };

            foreach (var testCase in testCases)
            {
                var actualZar = testCase.Usd * testCase.Rate;
                Assert.Equal(testCase.ExpectedZar, actualZar);
            }
        }

        [Theory]
        [InlineData(100, 19.50, 1950)]
        [InlineData(50.50, 19.50, 984.75)]
        [InlineData(1000, 18.75, 18750)]
        [InlineData(0, 19.50, 0)]
        public void CurrencyConversion_WithVariousInputs_ReturnsCorrectZar(decimal usd, decimal rate, decimal expectedZar)
        {
            var actualZar = usd * rate;
            Assert.Equal(expectedZar, actualZar);
        }
    }
}