namespace TechMove1.Services
{
    public interface ICurrencyService
    {
        Task<decimal> GetUsdToZarRate();
        Task<decimal> ConvertUsdToZar(decimal usdAmount);
    }
}