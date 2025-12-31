namespace Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;

public interface IErrorMessageProvider
{
    string GetMessage(string errorCode);
}
