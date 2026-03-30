using System.Runtime.Intrinsics.X86;
using Microsoft.Extensions.Configuration;
using TaskManagerAPI.Helpers;
using TaskManagerAPI.Models;
using Xunit;

namespace TaskManagerAPI.Tests;

public class JwtHelperTests
{
    // Build a fake IConfiguration with JWT settings — no appsettings.json needed
    private static JwtHelper CreateHelper()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "TestSecretKeyThatIsAtLeast32Characters!",
                ["Jwt:Issuer"] = "TestIssuer",
                ["Jwt:Audience"] = "TestAudience",
                ["Jwt:ExpiryHours"] = "1"
            })
            .Build();

        return new JwtHelper(config);
    }

    private static User MakeUser() => new()
    {
        Id = 42,
        Username = "jwtuser",
        Email = "jwt@example.com",
        PasswordHash = "hash",
        Role = "User"
    };

    [Fact]
    public void GenerateToken_ShouldReturnNonEmptyString()
    {
        var helper = CreateHelper();
        var token = helper.GenerateToken(MakeUser());

        Assert.False(string.IsNullOrWhiteSpace(token));
    }

    [Fact]
    public void GenerateToken_ShouldBe3PartJwt()
    {
        var helper = CreateHelper();
        var token = helper.GenerateToken(MakeUser());

        // JWT is always header.payload.signature
        Assert.Equal(3, token.Split('.').Length);
    }

    [Fact]
    public void GenerateToken_DifferentUsers_ProduceDifferentTokens()
    {
        var helper = CreateHelper();

        var user1 = MakeUser();
        var user2 = MakeUser();
        user2.Id = 99;
        user2.Email = "other@example.com";

        var token1 = helper.GenerateToken(user1);
        var token2 = helper.GenerateToken(user2);

        Assert.NotEqual(token1, token2);
    }
}