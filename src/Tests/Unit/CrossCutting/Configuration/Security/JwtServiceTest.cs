using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using NSubstitute;
using Shouldly;
using Wallet.Organization.CrossCutting.Configuration.Security;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Shared.v1.Constants;
using Wallet.Organization.Tests.Unit.Builders;

namespace Wallet.Organization.Tests.Unit.CrossCutting.Configuration.Security;

public sealed class JwtServiceTest
{
    private static readonly Guid Session = Guid.Parse(
        "99999999-8888-7777-6666-555555555555"
    );

    private static readonly DateTimeOffset Now = new(
        2026,
        8,
        12,
        9,
        0,
        0,
        TimeSpan.Zero
    );

    private readonly JwtService _sut = new(JwtBuilders.Settings(), ClockAt(Now));

    private static TimeProvider ClockAt(DateTimeOffset utcNow)
    {
        var clock = Substitute.For<TimeProvider>();
        clock.GetUtcNow().Returns(utcNow);
        return clock;
    }

    private static JwtSecurityToken Read(string token) =>
        new JwtSecurityTokenHandler().ReadJwtToken(token);

    private static string? ClaimOf(JwtSecurityToken token, string type) =>
        token
            .Claims.FirstOrDefault(claim =>
                string.Equals(claim.Type, type, StringComparison.Ordinal)
            )
            ?.Value;

    private static string HandCraftedToken(
        string tokenType,
        IEnumerable<Claim> claims,
        string secretKey = JwtBuilders.SecretKey,
        string issuer = JwtBuilders.Issuer,
        string audience = JwtBuilders.Audience,
        double lifetimeMinutes = 60
    )
    {
        var handler = new JwtSecurityTokenHandler();
        var issuedAt = DateTime.UtcNow.AddMinutes(Math.Min(lifetimeMinutes, 0) - 1);

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            IssuedAt = issuedAt,
            NotBefore = issuedAt,
            Expires = DateTime.UtcNow.AddMinutes(lifetimeMinutes),
            TokenType = tokenType,
            Issuer = issuer,
            Audience = audience,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
                SecurityAlgorithms.HmacSha256Signature
            ),
        };

        return handler.WriteToken(handler.CreateToken(descriptor));
    }

    private static Claim[] RefreshClaimsFor(string email) =>
        [
            new Claim(JwtRegisteredClaimNames.Email, email),
            new Claim(CustomClaimTypes.SessionId, Session.ToString()),
        ];

    [Fact]
    public void Issue_ShouldStampTheAccessTokenWithTheAccessType()
    {
        var tokens = _sut.Issue(JwtBuilders.User(), Session);

        Read(tokens.AccessToken).Header.Typ.ShouldBe(TokenTypes.Access);
    }

    [Fact]
    public void Issue_ShouldStampTheRefreshTokenWithTheRefreshType()
    {
        var tokens = _sut.Issue(JwtBuilders.User(), Session);

        Read(tokens.RefreshToken).Header.Typ.ShouldBe(TokenTypes.Refresh);
    }

    private static readonly string RoleOnTheWire =
        JwtSecurityTokenHandler.DefaultOutboundClaimTypeMap[ClaimTypes.Role];

    private static readonly string NameIdentifierOnTheWire =
        JwtSecurityTokenHandler.DefaultOutboundClaimTypeMap[ClaimTypes.NameIdentifier];

    [Fact]
    public void Issue_ShouldPutTheIdentityClaimsOnTheAccessToken()
    {
        var user = JwtBuilders.User();

        var accessToken = Read(_sut.Issue(user, Session).AccessToken);

        ClaimOf(accessToken, JwtRegisteredClaimNames.Email).ShouldBe(user.Email);
        ClaimOf(accessToken, RoleOnTheWire).ShouldBe(nameof(Role.User));
        ClaimOf(accessToken, NameIdentifierOnTheWire).ShouldBe(user.Id.ToString());
        ClaimOf(accessToken, CustomClaimTypes.SessionId).ShouldBe(Session.ToString());
    }

    [Fact]
    public void Issue_ShouldReportTheRefreshTokenExpiryFromTheConfiguredLifetime()
    {
        var tokens = _sut.Issue(JwtBuilders.User(), Session);

        tokens.RefreshTokenExpiresAt.ShouldBe(
            Now.UtcDateTime.AddDays(JwtBuilders.RefreshTokenDays)
        );
    }

    [Fact]
    public void Issue_ShouldGiveEachAccessTokenItsOwnJti()
    {
        var user = JwtBuilders.User();

        var first = ClaimOf(
            Read(_sut.Issue(user, Session).AccessToken),
            JwtRegisteredClaimNames.Jti
        );
        var second = ClaimOf(
            Read(_sut.Issue(user, Session).AccessToken),
            JwtRegisteredClaimNames.Jti
        );

        first.ShouldNotBeNullOrWhiteSpace();
        second.ShouldNotBe(first);
    }

    [Fact]
    public void Issue_WhenCalledTwiceInTheSameInstant_ShouldStillDifferTheRefreshToken()
    {
        var user = JwtBuilders.User();

        var first = _sut.Issue(user, Session).RefreshToken;
        var second = _sut.Issue(user, Session).RefreshToken;

        second.ShouldNotBe(first);
    }

    [Fact]
    public void Issue_ShouldKeepTheRefreshTokenFreeOfRoleAndIdentifier()
    {
        var refreshToken = Read(_sut.Issue(JwtBuilders.User(), Session).RefreshToken);

        ClaimOf(refreshToken, RoleOnTheWire).ShouldBeNull();
        ClaimOf(refreshToken, NameIdentifierOnTheWire).ShouldBeNull();
    }

    [Fact]
    public void ValidateRefreshToken_WhenTokenWasJustIssued_ShouldReturnThePrincipal()
    {
        var user = JwtBuilders.User();
        var tokens = _sut.Issue(user, Session);

        var result = _sut.ValidateRefreshToken(tokens.RefreshToken);

        result.ShouldNotBeNull();
        result.Value.Email.ShouldBe(user.Email);
        result.Value.SessionId.ShouldBe(Session);
    }

    [Fact]
    public void ValidateRefreshToken_ShouldCarryTheSessionAcrossARotation()
    {
        var first = _sut.Issue(JwtBuilders.User(), Session);

        var principal = _sut.ValidateRefreshToken(first.RefreshToken);
        var second = _sut.Issue(JwtBuilders.User(), principal!.Value.SessionId);

        _sut.ValidateRefreshToken(second.RefreshToken)!
            .Value.SessionId.ShouldBe(Session);
    }

    [Fact]
    public void ValidateRefreshToken_WhenGivenAnAccessToken_ShouldReject()
    {
        var tokens = _sut.Issue(JwtBuilders.User(), Session);

        _sut.ValidateRefreshToken(tokens.AccessToken).ShouldBeNull();
    }

    [Fact]
    public void ValidateRefreshToken_WhenTypeHeaderIsMissing_ShouldReject()
    {
        var token = HandCraftedToken("JWT", RefreshClaimsFor("ada@wallet.dev"));

        _sut.ValidateRefreshToken(token).ShouldBeNull();
    }

    [Fact]
    public void ValidateRefreshToken_WhenSignedWithAnotherKey_ShouldReject()
    {
        var token = HandCraftedToken(
            TokenTypes.Refresh,
            RefreshClaimsFor("ada@wallet.dev"),
            secretKey: JwtBuilders.OtherSecretKey
        );

        _sut.ValidateRefreshToken(token).ShouldBeNull();
    }

    [Fact]
    public void ValidateRefreshToken_WhenIssuerDoesNotMatch_ShouldReject()
    {
        var token = HandCraftedToken(
            TokenTypes.Refresh,
            RefreshClaimsFor("ada@wallet.dev"),
            issuer: "someone.else"
        );

        _sut.ValidateRefreshToken(token).ShouldBeNull();
    }

    [Fact]
    public void ValidateRefreshToken_WhenAudienceDoesNotMatch_ShouldReject()
    {
        var token = HandCraftedToken(
            TokenTypes.Refresh,
            RefreshClaimsFor("ada@wallet.dev"),
            audience: "someone.else"
        );

        _sut.ValidateRefreshToken(token).ShouldBeNull();
    }

    [Fact]
    public void ValidateRefreshToken_WhenTokenHasExpired_ShouldReject()
    {
        var token = HandCraftedToken(
            TokenTypes.Refresh,
            RefreshClaimsFor("ada@wallet.dev"),
            lifetimeMinutes: -1
        );

        _sut.ValidateRefreshToken(token).ShouldBeNull();
    }

    [Fact]
    public void ValidateRefreshToken_WhenSessionIdClaimIsMissing_ShouldReject()
    {
        var token = HandCraftedToken(
            TokenTypes.Refresh,
            [new Claim(JwtRegisteredClaimNames.Email, "ada@wallet.dev")]
        );

        _sut.ValidateRefreshToken(token).ShouldBeNull();
    }

    [Fact]
    public void ValidateRefreshToken_WhenEmailClaimIsMissing_ShouldReject()
    {
        var token = HandCraftedToken(
            TokenTypes.Refresh,
            [new Claim(CustomClaimTypes.SessionId, Session.ToString())]
        );

        _sut.ValidateRefreshToken(token).ShouldBeNull();
    }

    [Fact]
    public void ValidateRefreshToken_WhenSessionIdIsNotAGuid_ShouldReject()
    {
        var token = HandCraftedToken(
            TokenTypes.Refresh,
            [
                new Claim(JwtRegisteredClaimNames.Email, "ada@wallet.dev"),
                new Claim(CustomClaimTypes.SessionId, "not-a-guid"),
            ]
        );

        _sut.ValidateRefreshToken(token).ShouldBeNull();
    }

    [Fact]
    public void ValidateRefreshToken_WhenClaimTypeIsRepeated_ShouldNotThrow()
    {
        var token = HandCraftedToken(
            TokenTypes.Refresh,
            [
                new Claim(JwtRegisteredClaimNames.Email, "ada@wallet.dev"),
                new Claim(JwtRegisteredClaimNames.Email, "grace@wallet.dev"),
                new Claim(CustomClaimTypes.SessionId, Session.ToString()),
            ]
        );

        var result = _sut.ValidateRefreshToken(token);

        result.ShouldNotBeNull();
        result.Value.Email.ShouldBe("ada@wallet.dev");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-a-token")]
    [InlineData("aaa.bbb.ccc")]
    public void ValidateRefreshToken_WhenTokenIsUnusable_ShouldRejectWithoutThrowing(
        string token
    )
    {
        _sut.ValidateRefreshToken(token).ShouldBeNull();
    }
}
