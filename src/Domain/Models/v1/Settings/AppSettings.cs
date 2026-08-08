using System.Text.Json.Serialization;

namespace Wallet.Organization.Domain.Models.v1.Settings;

public class AppSettings
{
    [JsonPropertyName("DatabaseConnections")]
    public IEnumerable<DatabaseConnection>? DatabaseConnections { get; set; }

    [JsonPropertyName("Security")]
    public Security? Security { get; set; }

    [JsonPropertyName("JwtConfig")]
    public JwtConfig? JwtConfig { get; set; }

    [JsonPropertyName("BusinessTimeZoneId")]
    public string? BusinessTimeZoneId { get; set; }
}
