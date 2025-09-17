namespace Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;
public interface INotificationContext
{
    void AddError(Error error);
    void AddErrors(List<Error> errors);
    void AddWarning(Warning warning);
    void AddWarnings(List<Warning> warnings);
    bool HasErrors { get; }
    bool HasWarnings { get; }
    List<Error> Errors { get; }
    List<Warning> Warnings { get; }
    void Clear();
}
