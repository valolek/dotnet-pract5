using System.Globalization;

namespace Shop.Api.Services;

public class PriceFormatter
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("uk-UA");

    public string Format(decimal price) => $"{price.ToString("N2", Culture)} грн";
}
