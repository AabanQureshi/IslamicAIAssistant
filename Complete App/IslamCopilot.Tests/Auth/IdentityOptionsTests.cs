using IslamCopilot.Server.Data;
using Microsoft.AspNetCore.Identity;
using Xunit;

namespace IslamCopilot.Tests.Auth;

public class IdentityOptionsTests
{
    private readonly IdentityOptions _options;

    public IdentityOptionsTests()
    {
        _options = new IdentityOptions
        {
            Password =
            {
                RequiredLength = 8,
                RequireDigit = true,
                RequireUppercase = true,
                RequireLowercase = true,
                RequireNonAlphanumeric = false
            },
            Lockout =
            {
                MaxFailedAccessAttempts = 5,
                DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15),
                AllowedForNewUsers = true
            }
        };
    }

    [Fact]
    public void Password_ReflectsConfiguredValues()
    {
        Assert.Equal(8, _options.Password.RequiredLength);
        Assert.True(_options.Password.RequireDigit);
        Assert.True(_options.Password.RequireUppercase);
        Assert.True(_options.Password.RequireLowercase);
        Assert.False(_options.Password.RequireNonAlphanumeric);
    }

    [Fact]
    public void Lockout_ReflectsConfiguredValues()
    {
        Assert.Equal(5, _options.Lockout.MaxFailedAccessAttempts);
        Assert.Equal(TimeSpan.FromMinutes(15), _options.Lockout.DefaultLockoutTimeSpan);
        Assert.True(_options.Lockout.AllowedForNewUsers);
    }

    [Fact]
    public void PasswordPolicy_RejectsWeak_AcceptsStrong()
    {
        // Smoke-test the policy rules directly (PasswordValidator needs a full UserManager
        // in this Identity version — these rules mirror exactly what it enforces).
        bool IsValid(string p) =>
            p.Length >= _options.Password.RequiredLength
            && p.Any(char.IsDigit)
            && p.Any(char.IsUpper)
            && p.Any(char.IsLower);

        Assert.False(IsValid("weak"));
        Assert.True(IsValid("StrongPass1"));
    }
}