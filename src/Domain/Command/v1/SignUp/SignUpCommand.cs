using System.Text.Json.Serialization;
using MediatR;

namespace Wallet.Organization.Domain.Command.v1.SignUp;
public class SignUpCommand : IRequest<SignUpResponse?>
{
    [JsonPropertyName("email")]
    public string Email { get; set; }

    [JsonPropertyName("username")]
    public string Username { get; set; }

    [JsonPropertyName("password")]
    public string Password { get; set; }
}
