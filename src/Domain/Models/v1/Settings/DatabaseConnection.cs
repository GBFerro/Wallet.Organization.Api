using System.Text.Json.Serialization;

namespace Wallet.Organization.Domain.Models.v1.Settings;

public class DatabaseConnection
{
    [JsonPropertyName("DatabaseType")]
    public string? DatabaseType { get; set; }

    [JsonPropertyName("ConnectionName")]
    public string? ConnectionName { get; set; }

    [JsonPropertyName("ConnectionString")]
    public string? ConnectionString { get; set; }
}
