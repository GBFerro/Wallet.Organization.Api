using System.Globalization;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;

namespace Wallet.Organization.CrossCutting.Exceptions.Configuration;

public class ErrorMessageProvider(
    IReadOnlyDictionary<string, Dictionary<string, string>> byCulture
) : IErrorMessageProvider
{
    private const string DefaultCulture = "pt-BR";

    public string GetMessage(string errorCode) => GetMessage(errorCode, []);

    public string GetMessage(string errorCode, object[] args)
    {
        var culture = CultureInfo.CurrentUICulture.Name;

        var dict =
            byCulture.GetValueOrDefault(culture)
            ?? byCulture.GetValueOrDefault(DefaultCulture);

        if (dict is null || !dict.TryGetValue(errorCode, out var template))
        {
            // TODO: Add logger to log missing error code
            return errorCode;
        }

        var cultureInfo = culture is not null
            ? CultureInfo.GetCultureInfo(culture)
            : CultureInfo.InvariantCulture;

        return args.Length > 0 ? string.Format(cultureInfo, template, args) : template;
    }
}
