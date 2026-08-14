using Wallet.Organization.CrossCutting.Exceptions.Configuration;

namespace Wallet.Organization.Tests.Unit.Builders;

public static class TestErrors
{
    public static Error OfType(string type, string code = ErrorCatalog.Generic) =>
        new(type, code);
}
