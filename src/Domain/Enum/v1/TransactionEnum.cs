using System.Text.Json.Serialization;

namespace Wallet.Organization.Domain.Enum.v1;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TransactionEnum
{
    None = -1,
    Income,
    Expense,
    Investment,
    Other,
}
