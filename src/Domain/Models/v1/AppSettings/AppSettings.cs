using System.Text.Json.Serialization;

namespace Wallet.Organization.Domain.Models.v1.AppSettings;

public class AppSettings
{
    [JsonPropertyName("DatabaseConnections")]
    public IEnumerable<DatabaseConnection> DatabaseConnections { get; set; }

    [JsonPropertyName("Security")]
    public Security Security { get; set; }

    [JsonPropertyName("JwtConfig")]
    public JwtConfig JwtConfig { get; set; }
}
