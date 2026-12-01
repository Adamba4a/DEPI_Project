using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MedicineFinder.Core.DTOs.Auth;
using MedicineFinder.Infrastructure.Data;
using MedicineFinder.Infrastructure.Services;
using Xunit;

namespace MedicineFinder.Tests;

public class AuthServiceTests
{
    private static IConfiguration BuildConfig() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Secret"] = "unit-test-jwt-secret-key-32-chars!!",
                ["Jwt:Issuer"] = "MedicineFinder",
                ["Jwt:Audience"] = "MedicineFinder",
                ["Jwt:ExpiryMinutes"] = "60",
                ["Encryption:Key"] = "unit-test-aes256-encryption-key!!"
            })
            .Build();

    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public void AesEncryptionService_RoundTripsAndUsesRandomNonce()
    {
        var service = new AesEncryptionService(BuildConfig());
        const string healthNote = "Type 2 diabetes, Hypertension";

        var cipher1 = service.Encrypt(healthNote);
        var cipher2 = service.Encrypt(healthNote);

        Assert.NotEqual(healthNote, cipher1);
        Assert.NotEqual(cipher1, cipher2);
        Assert.Equal(healthNote, service.Decrypt(cipher1));
        Assert.Equal(healthNote, service.Decrypt(cipher2));
    }

    [Fact]
    public void AesEncryptionService_ThrowsOnTamperedCiphertext()
    {
        var service = new AesEncryptionService(BuildConfig());
        var cipher = service.Encrypt("Asthma");
        var bytes = Convert.FromBase64String(cipher);
        bytes[^1] ^= 0xFF;
        var tampered = Convert.ToBase64String(bytes);

        Assert.ThrowsAny<CryptographicException>(() => service.Decrypt(tampered));
    }

    [Fact]
    public async Task RegisterAsync_HashesPassword_EncryptsHealthData_AndCreatesSession()
    {
        await using var db = CreateDbContext();
        var config = BuildConfig();
        var encryption = new AesEncryptionService(config);
        var auth = new AuthService(db, new JwtService(config), encryption);

        var request = new RegisterRequest(
            Name: "Sara Ahmed",
            Username: "sara.ahmed@example.com",
            Password: "StrongPassword123!",
            Age: 34,
            ChronicDiseases: "Asthma, Diabetes"
        );

        var response = await auth.RegisterAsync(request);

        Assert.True(response.PatientId > 0);
        Assert.Equal("Sara Ahmed", response.Name);
        Assert.Equal("sara.ahmed@example.com", response.Username);
        Assert.False(string.IsNullOrWhiteSpace(response.Token));

        var savedPatient = await db.Patients.SingleAsync();
        Assert.NotEqual(request.Password, savedPatient.PasswordHash);
        Assert.True(BCrypt.Net.BCrypt.Verify(request.Password, savedPatient.PasswordHash));
        Assert.NotNull(savedPatient.ChronicDiseases);
        Assert.NotEqual("Asthma, Diabetes", savedPatient.ChronicDiseases);
        Assert.Equal("Asthma, Diabetes", encryption.Decrypt(savedPatient.ChronicDiseases!));

        var savedSession = await db.Sessions.SingleAsync();
        Assert.Equal(savedPatient.PatientId, savedSession.PatientId);
        Assert.Equal(response.Token, savedSession.JwtToken);
    }

    [Fact]
    public async Task RegisterAsync_AllowsBypassingOptionalChronicDiseases()
    {
        await using var db = CreateDbContext();
        var config = BuildConfig();
        var auth = new AuthService(db, new JwtService(config), new AesEncryptionService(config));

        var response = await auth.RegisterAsync(new RegisterRequest(
            Name: "Omar Ali",
            Username: "omar_ali",
            Password: "Password123!",
            Age: 28,
            ChronicDiseases: null
        ));

        Assert.Equal("omar_ali", response.Username);
        var savedPatient = await db.Patients.SingleAsync();
        Assert.Null(savedPatient.ChronicDiseases);
    }

    [Fact]
    public async Task RegisterAsync_RejectsDuplicateUsernameCaseInsensitive()
    {
        await using var db = CreateDbContext();
        var config = BuildConfig();
        var auth = new AuthService(db, new JwtService(config), new AesEncryptionService(config));

        await auth.RegisterAsync(new RegisterRequest("User One", "UserOne@mail.com", "Password123!", 25));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            auth.RegisterAsync(new RegisterRequest("User Two", "userone@mail.com", "Password123!", 30))
        );
    }

    [Fact]
    public async Task LoginAsync_SucceedsWithCaseInsensitiveEmailOrUsername_AndCreatesSession()
    {
        await using var db = CreateDbContext();
        var config = BuildConfig();
        var auth = new AuthService(db, new JwtService(config), new AesEncryptionService(config));

        await auth.RegisterAsync(new RegisterRequest("Nadia Hassan", "nadia@medicinefinder.local", "Password123!", 40));

        var loginResp = await auth.LoginAsync(new LoginRequest("NADIA@medicinefinder.local", "Password123!"));

        Assert.Equal("Nadia Hassan", loginResp.Name);
        Assert.False(string.IsNullOrWhiteSpace(loginResp.Token));
        Assert.Equal(2, await db.Sessions.CountAsync());
    }

    [Fact]
    public async Task LoginAsync_ReturnsGenericErrorMessage_ForWrongUserOrWrongPassword()
    {
        await using var db = CreateDbContext();
        var config = BuildConfig();
        var auth = new AuthService(db, new JwtService(config), new AesEncryptionService(config));

        await auth.RegisterAsync(new RegisterRequest("User", "user@test.com", "Password123!", 30));

        var unknownUserEx = await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            auth.LoginAsync(new LoginRequest("nobody@test.com", "Password123!"))
        );
        var wrongPassEx = await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            auth.LoginAsync(new LoginRequest("user@test.com", "WrongPassword!"))
        );

        Assert.Equal("Invalid credentials provided.", unknownUserEx.Message);
        Assert.Equal(unknownUserEx.Message, wrongPassEx.Message);
    }

    [Fact]
    public async Task GetProfileAndLogout_DecryptsHealthData_AndInvalidatesSession()
    {
        await using var db = CreateDbContext();
        var config = BuildConfig();
        var auth = new AuthService(db, new JwtService(config), new AesEncryptionService(config));

        var reg = await auth.RegisterAsync(new RegisterRequest(
            "Sara Test",
            "sara@test.com",
            "Password123!",
            46,
            "Type 2 diabetes"
        ));

        var profile = await auth.GetProfileAsync(reg.PatientId);
        Assert.NotNull(profile);
        Assert.Equal("Type 2 diabetes", profile!.ChronicDiseases);

        await auth.LogoutAsync(reg.PatientId, reg.Token);
        Assert.Empty(await db.Sessions.ToListAsync());
    }
}
