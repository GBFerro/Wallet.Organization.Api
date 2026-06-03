namespace Wallet.Organization.CrossCutting.Exceptions.Configuration;

public record struct Warning(string Code, string Message)
{
    public static Warning None => new(string.Empty, string.Empty);

    public static Warning Custom(string code, string message) => new(code, message);
}
