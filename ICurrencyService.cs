using System.ServiceModel;

namespace ZavaCurrencyService
{
    [ServiceContract]
    public interface ICurrencyService
    {
        [OperationContract]
        CurrencyRateData GetRate(string fromCurrency, string toCurrency);

        [OperationContract]
        string[] GetSupportedCurrencies();

        [OperationContract]
        decimal ConvertAmount(decimal amount, string fromCurrency, string toCurrency);
    }
}
