using System.Text.Json.Serialization;

namespace Wallet.Organization.Domain.Models.v1.AppSettings;

public class Security
{
    [JsonPropertyName("KeySize")]
    public int KeySize { get; set; }

    [JsonPropertyName("Iterations")]
    public int Iterations { get; set; }
}
