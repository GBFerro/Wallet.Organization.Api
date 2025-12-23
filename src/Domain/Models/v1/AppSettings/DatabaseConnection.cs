using System.Text.Json.Serialization;

namespace Wallet.Organization.Domain.Models.v1.AppSettings;

public class DatabaseConnection
{
    [JsonPropertyName("DatabaseType")]
    public string DatabaseType { get; set; }

    [JsonPropertyName("ConnectionName")]
    public string ConnectionName { get; set; }

    [JsonPropertyName("ConnectionString")]
    public string ConnectionString { get; set; }
}
