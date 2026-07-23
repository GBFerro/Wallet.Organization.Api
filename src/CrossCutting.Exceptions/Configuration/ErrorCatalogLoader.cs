using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Wallet.Organization.CrossCutting.Exceptions.Configuration;

public static partial class ErrorCatalogLoader
{
    public static IReadOnlyDictionary<
        string,
        Dictionary<string, string>
    > LoadEmbeddedCatalogs()
    {
        var assembly = typeof(ErrorCatalogLoader).Assembly;

        var result = new Dictionary<string, Dictionary<string, string>>(
            StringComparer.OrdinalIgnoreCase
        );

        foreach (var resourceName in assembly.GetManifestResourceNames())
        {
            var match = CatalogPattern.Match(resourceName);
            if (!match.Success)
            {
                continue;
            }

            var culture = NormalizeCulture(match.Groups["culture"].Value);

            using var stream =
                assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException(
                    $"Recurso '{resourceName}' listado no manifesto mas não pôde ser aberto."
                );

            using var reader = new StreamReader(stream);
            var json = reader.ReadToEnd();

            var messages =
                JsonSerializer.Deserialize<Dictionary<string, string>>(json)
                ?? throw new InvalidOperationException(
                    $"O catálogo '{resourceName}' está vazio ou é um JSON inválido."
                );

            result[culture] = messages;
        }

        if (result.Count == 0)
        {
            throw new InvalidOperationException(
                "Nenhum catálogo de mensagens foi encontrado nos embedded resources. "
                    + "Confirme que os arquivos 'catalog.*.json' estão marcados como <EmbeddedResource> no .csproj."
            );
        }

        return result;
    }

    private static string NormalizeCulture(string raw)
    {
        try
        {
            return CultureInfo.GetCultureInfo(raw).Name;
        }
        catch (CultureNotFoundException)
        {
            throw new InvalidOperationException(
                $"O catálogo declara a cultura '{raw}', que não é uma cultura válida."
            );
        }
    }

    [GeneratedRegex(
        @"catalog\.(?<culture>[a-zA-Z]{2}(?:-[a-zA-Z]{2,4})?)\.json$",
        RegexOptions.IgnoreCase | RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 100
    )]
    private static partial Regex CatalogPattern { get; }
}
