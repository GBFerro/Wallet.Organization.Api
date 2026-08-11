using System.Reflection;
using Shouldly;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;

namespace Wallet.Organization.Tests.Unit.CrossCutting.Exceptions;

public sealed class ErrorCatalogSyncTest
{
    private static readonly IReadOnlyDictionary<
        string,
        Dictionary<string, string>
    > Catalogs = ErrorCatalogLoader.LoadEmbeddedCatalogs();

    private static readonly IReadOnlyList<string> DeclaredCodes =
    [
        .. typeof(ErrorCatalog)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!),
    ];

    private static readonly string[] ShippedCultures = ["en-US", "pt-BR"];

    public static TheoryData<string> Cultures()
    {
        var cultures = new TheoryData<string>();

        foreach (var culture in Catalogs.Keys)
        {
            cultures.Add(culture);
        }

        return cultures;
    }

    private static string Join(IEnumerable<string> codes) => string.Join(", ", codes);

    [Fact]
    public void ErrorCatalog_ShouldDeclareAtLeastOneCode()
    {
        DeclaredCodes.ShouldNotBeEmpty();
    }

    [Fact]
    public void LoadEmbeddedCatalogs_ShouldEmbedEveryShippedCulture()
    {
        Catalogs.Keys.ShouldBe(ShippedCultures, ignoreOrder: true);
    }

    [Fact]
    public void ErrorCatalog_ShouldNotDeclareTheSameCodeTwice()
    {
        var duplicates = DeclaredCodes
            .GroupBy(code => code, StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToList();

        duplicates.ShouldBeEmpty($"declared more than once: {Join(duplicates)}");
    }

    [Theory]
    [MemberData(nameof(Cultures))]
    public void Catalog_ShouldTranslateEveryCodeDeclaredInErrorCatalog(string culture)
    {
        var untranslated = DeclaredCodes
            .Except(Catalogs[culture].Keys, StringComparer.Ordinal)
            .ToList();

        untranslated.ShouldBeEmpty(
            $"{culture} has no message for: {Join(untranslated)}"
        );
    }

    [Theory]
    [MemberData(nameof(Cultures))]
    public void Catalog_ShouldNotTranslateCodesErrorCatalogDoesNotDeclare(
        string culture
    )
    {
        var orphans = Catalogs[culture]
            .Keys.Except(DeclaredCodes, StringComparer.Ordinal)
            .ToList();

        orphans.ShouldBeEmpty($"{culture} declares unknown keys: {Join(orphans)}");
    }

    [Theory]
    [MemberData(nameof(Cultures))]
    public void Catalog_ShouldNotLeaveAMessageBlank(string culture)
    {
        var blank = Catalogs[culture]
            .Where(entry => string.IsNullOrWhiteSpace(entry.Value))
            .Select(entry => entry.Key)
            .ToList();

        blank.ShouldBeEmpty($"{culture} has blank messages for: {Join(blank)}");
    }
}
