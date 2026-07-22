using System.Text.Json.Serialization;

namespace Wallet.Organization.Domain.Enum;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum Period
{
    None = -1,
    ThisYear,
    Year,
    ThisSemester,
    Semester,
    ThisQuarter,
    Quarter,
    ThisTrimester,
    Trimester,
}
