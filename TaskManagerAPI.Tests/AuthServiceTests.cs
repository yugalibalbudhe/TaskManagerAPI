using Microsoft.EntityFrameworkCore;
using Moq;
using TaskManagerAPI.Data;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Helpers;
using TaskManagerAPI.Models;
using TaskManagerAPI.Services;
using Xunit;

namespace TaskManagerAPI.Tests;

public class AuthServiceTests
{
    // ── Helpers ───────────────────────────────────────────────────────────

    // Creates a fresh in-memory database for each test
    // Each test gets a unique name so they never share state
    private static AppDbContext CreateDb(string name)
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(name)
            .Options;
        return new AppDbContext(opts);
    }

    // Creates a fake IJwtHelper using Moq — returns a predictable token string
    private static Mock<IJwtHelper> MockJwt(string token = "mock.jwt.token")
    {
        var mock = new Mock<IJwtHelper>();
        mock.Setup(j => j.GenerateToken(It.IsAny<User>())).Returns(token);
        return mock;
    }

    // ── Register tests ────────────────────────────────────────────────────

    [Fact]
    public async Task Register_ShouldCreateUserAndReturnToken()
    {
        // Arrange
        using var db = CreateDb(nameof(Register_ShouldCreateUserAndReturnToken));
        var jwt = MockJwt("test-token");
        var service = new AuthService(db, jwt.Object);

        // Act
        var result = await service.RegisterAsync(
            new RegisterRequest("alice", "alice@example.com", "Password123!"));

        // Assert
        Assert.Equal("test-token", result.Token);
        Assert.Equal("alice", result.User.Username);
        Assert.Equal("User", result.User.Role);
    }

    [Fact]
    public async Task Register_DuplicateEmail_ShouldThrow()
    {
        using var db = CreateDb(nameof(Register_DuplicateEmail_ShouldThrow));

        // Seed an existing user
        db.Users.Add(new User
        {
            Username = "existing",
            Email = "dup@example.com",
            PasswordHash = "hash",
            Role = "User"
        });
        db.SaveChanges();

        var service = new AuthService(db, MockJwt().Object);

        // Assert — registering same email should throw
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.RegisterAsync(
                new RegisterRequest("newuser", "dup@example.com", "Password123!")));
    }

    [Fact]
    public async Task Register_ShouldHashPassword()
    {
        using var db = CreateDb(nameof(Register_ShouldHashPassword));
        var service = new AuthService(db, MockJwt().Object);

        await service.RegisterAsync(
            new RegisterRequest("bob", "bob@example.com", "MySecret!"));

        var user = db.Users.First(u => u.Email == "bob@example.com");

        // Password should never be stored as plain text
        Assert.NotEqual("MySecret!", user.PasswordHash);
        Assert.True(BCrypt.Net.BCrypt.Verify("MySecret!", user.PasswordHash));
    }

    // ── Login tests ───────────────────────────────────────────────────────

    [Fact]
    public async Task Login_ValidCredentials_ShouldReturnToken()
    {
        using var db = CreateDb(nameof(Login_ValidCredentials_ShouldReturnToken));
        db.Users.Add(new User
        {
            Username = "carol",
            Email = "carol@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("SecurePass!"),
            Role = "User"
        });
        db.SaveChanges();

        var jwt = MockJwt("carol-token");
        var service = new AuthService(db, jwt.Object);

        var result = await service.LoginAsync(
            new LoginRequest("carol@example.com", "SecurePass!"));

        Assert.Equal("carol-token", result.Token);
        Assert.Equal("carol", result.User.Username);
    }

    [Fact]
    public async Task Login_WrongPassword_ShouldThrowUnauthorized()
    {
        using var db = CreateDb(nameof(Login_WrongPassword_ShouldThrowUnauthorized));
        db.Users.Add(new User
        {
            Username = "dave",
            Email = "dave@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("RealPass!"),
            Role = "User"
        });
        db.SaveChanges();

        var service = new AuthService(db, MockJwt().Object);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.LoginAsync(new LoginRequest("dave@example.com", "WrongPass!")));
    }

    [Fact]
    public async Task Login_NonExistentEmail_ShouldThrowUnauthorized()
    {
        using var db = CreateDb(nameof(Login_NonExistentEmail_ShouldThrowUnauthorized));
        var service = new AuthService(db, MockJwt().Object);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.LoginAsync(new LoginRequest("ghost@example.com", "anything")));
    }

    [Fact]
    public async Task GetUserById_NotFound_ReturnsNull()
    {
        using var db = CreateDb(nameof(GetUserById_NotFound_ReturnsNull));
        var service = new AuthService(db, MockJwt().Object);

        var result = await service.GetUserByIdAsync(9999);

        Assert.Null(result);
    }
}