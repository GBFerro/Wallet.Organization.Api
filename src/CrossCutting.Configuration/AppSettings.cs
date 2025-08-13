using System.Text.Json.Serialization;

namespace Wallet.Organization.CrossCutting.Configuration;

public class AppSettings
{
    [JsonPropertyName("DatabaseConnections")]
    public IEnumerable<DatabaseConnection> DatabaseConnections { get; set; }
}
