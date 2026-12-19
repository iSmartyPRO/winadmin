using WinAdmin.Core.Security;

namespace WinAdmin.Tests;

public sealed class TotpTests
{
    [Fact]
    public void RoundTrip_Base32_And_Verify()
    {
        var secret = Totp.GenerateSecret();
        var b32 = Totp.ToBase32(secret);
        var restored = Totp.FromBase32(b32);
        Assert.Equal(secret, restored);

        var step = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / Totp.StepSeconds;
        var code = Totp.ComputeCode(secret, step);
        Assert.True(Totp.Verify(secret, code));
        Assert.False(Totp.Verify(secret, "000000"));
    }
}
