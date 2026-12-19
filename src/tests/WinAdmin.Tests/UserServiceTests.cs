using Microsoft.EntityFrameworkCore;
using WinAdmin.Core.Models;
using WinAdmin.Core.Security;
using WinAdmin.Infrastructure.Security;
using WinAdmin.Infrastructure.Storage;

namespace WinAdmin.Tests;

public sealed class UserServiceTests : IDisposable
{
    private readonly WinAdminDbContext _db;
    private readonly UserService _sut;

    public UserServiceTests()
    {
        var opts = new DbContextOptionsBuilder<WinAdminDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new WinAdminDbContext(opts);
        _sut = new UserService(_db);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task CreateAsync_StoresHashedPassword()
    {
        var req = new CreateUserRequest { Login = "alice", Password = "Secret1!Long", Scopes = ["admin"] };
        var dto = await _sut.CreateAsync(req);

        var entity = await _db.Users.FirstAsync(u => u.Login == "alice");
        Assert.NotEqual("Secret1!Long", entity.PasswordHash);
        Assert.Equal("alice", dto.Login);
        Assert.Contains("admin", dto.Scopes);
    }

    [Fact]
    public async Task CreateAsync_RejectsShortPassword()
    {
        await Assert.ThrowsAsync<PasswordTooWeakException>(() =>
            _sut.CreateAsync(new CreateUserRequest { Login = "short", Password = "too-short", Scopes = [] }));
    }

    [Fact]
    public async Task Authenticate_CorrectPassword_ReturnsPrincipal()
    {
        await _sut.CreateAsync(new CreateUserRequest { Login = "bob", Password = "Pass1!Long12", Scopes = ["system.read"] });
        var result = await _sut.AuthenticateAsync("bob", "Pass1!Long12", null);
        Assert.Equal(LoginFailureReason.None, result.Failure);
        Assert.Equal("bob", result.Principal!.Login);
    }

    [Fact]
    public async Task Authenticate_WrongPassword_Fails()
    {
        await _sut.CreateAsync(new CreateUserRequest { Login = "carol", Password = "Pass1!Long12", Scopes = [] });
        var result = await _sut.AuthenticateAsync("carol", "wrong", null);
        Assert.Equal(LoginFailureReason.InvalidCredentials, result.Failure);
    }

    [Fact]
    public async Task Authenticate_InactiveUser_Fails()
    {
        var dto = await _sut.CreateAsync(new CreateUserRequest { Login = "dave", Password = "Pass1!Long12", Scopes = [] });
        await _sut.SetActiveAsync(dto.Id, false);
        var result = await _sut.AuthenticateAsync("dave", "Pass1!Long12", null);
        Assert.Equal(LoginFailureReason.Inactive, result.Failure);
    }

    [Fact]
    public async Task ChangePasswordAsync_UpdatesHash()
    {
        var dto = await _sut.CreateAsync(new CreateUserRequest { Login = "eve", Password = "Old1!LongPwd", Scopes = [] });
        await _sut.ChangePasswordAsync(dto.Id, "New1!LongPwd");
        Assert.Equal(LoginFailureReason.None, (await _sut.AuthenticateAsync("eve", "New1!LongPwd", null)).Failure);
        Assert.Equal(LoginFailureReason.InvalidCredentials, (await _sut.AuthenticateAsync("eve", "Old1!LongPwd", null)).Failure);
    }

    [Fact]
    public async Task Authenticate_LocksOutAfterFailures()
    {
        await _sut.CreateAsync(new CreateUserRequest { Login = "lock", Password = "Pass1!Long12", Scopes = [] });
        for (int i = 0; i < LoginLockout.MaxFailedAttempts; i++)
            await _sut.AuthenticateAsync("lock", "bad", null);

        var result = await _sut.AuthenticateAsync("lock", "Pass1!Long12", null);
        Assert.Equal(LoginFailureReason.LockedOut, result.Failure);
    }

    [Fact]
    public async Task Totp_RequiredWhenEnabled()
    {
        var dto = await _sut.CreateAsync(new CreateUserRequest { Login = "mfa", Password = "Pass1!Long12", Scopes = [] });
        var setup = await _sut.BeginTotpSetupAsync(dto.Id);
        var secret = Totp.FromBase32(setup.SharedKey);
        var code = Totp.ComputeCode(secret, DateTimeOffset.UtcNow.ToUnixTimeSeconds() / Totp.StepSeconds);
        Assert.True(await _sut.EnableTotpAsync(dto.Id, code));

        var missing = await _sut.AuthenticateAsync("mfa", "Pass1!Long12", null);
        Assert.Equal(LoginFailureReason.MfaRequired, missing.Failure);

        var okCode = Totp.ComputeCode(secret, DateTimeOffset.UtcNow.ToUnixTimeSeconds() / Totp.StepSeconds);
        var ok = await _sut.AuthenticateAsync("mfa", "Pass1!Long12", okCode);
        Assert.Equal(LoginFailureReason.None, ok.Failure);
    }
}
