using Wallet.Organization.CrossCutting.Exceptions.Configuration;

namespace Wallet.Organization.Tests.Unit.Builders;

public static class TestErrors
{
    public static Error WithCode(string code, string messageKey = "error.generic") =>
        new(code, messageKey);
}
