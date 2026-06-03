using System.Text.Json.Serialization;

namespace Wallet.Organization.Domain.Enum.v1;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PaymentMethodEnum
{
    None = -1,
    Pix,
    Cash,
    CreditCard,
    DebitCard,
    Other,
}
