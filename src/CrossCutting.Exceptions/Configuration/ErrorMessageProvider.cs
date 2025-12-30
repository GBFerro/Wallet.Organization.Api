using System.Text.Json;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;

namespace Wallet.Organization.CrossCutting.Exceptions.Configuration;

public class ErrorMessageProvider : IErrorMessageProvider
{
    private readonly Lazy<Dictionary<string, string>> _messages;

    public ErrorMessageProvider(string filePath)
    {
        var json = File.ReadAllText(filePath);
        _messages = JsonSerializer.Deserialize<Lazy<Dictionary<string, string>>>(json)
                    ?? new Lazy<Dictionary<string, string>>();
    }

    public string GetMessage(string errorCode)
    {
        return _messages.Value.TryGetValue(errorCode, out var message)
            ? message
            : "An unknown error occurred";
    }
}
