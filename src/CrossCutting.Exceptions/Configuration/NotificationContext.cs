using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;

namespace Wallet.Organization.CrossCutting.Exceptions.Configuration;

public class NotificationContext : INotificationContext
{
    private readonly List<Error> _errors = new();
    private readonly List<Warning> _warnings = new();

    public bool HasErrors => _errors.Any();
    public bool HasWarnings => _warnings.Any();
    public List<Error> Errors => _errors.ToList();
    public List<Warning> Warnings => _warnings.ToList();

    public void AddError(Error error) => _errors.Add(error);
    public void AddErrors(List<Error> errors) => _errors.AddRange(errors);
    public void AddWarning(Warning warning) => _warnings.Add(warning);
    public void AddWarnings(List<Warning> warnings) => _warnings.AddRange(warnings);
    public void Clear()
    {
        _errors.Clear();
        _warnings.Clear();
    }
}
