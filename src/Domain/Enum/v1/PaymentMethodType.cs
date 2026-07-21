using System.Text.Json.Serialization;

namespace Wallet.Organization.Domain.Enum.v1;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PaymentMethodType
{
    None = -1,
    Pix,
    Cash,
    CreditCard,
    DebitCard,
    Other,
}
