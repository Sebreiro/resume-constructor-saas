using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.DAL.Accounts;

/// <summary>
/// Sets the options of Identity in one place, with the numbers of <see cref="AccountStoreOptions"/>: the rules
/// of an account and its lockout, the iteration count of the password hash, the lifetime of the verification
/// link, which Identity's default token provider makes, and the lifetime of the reset link, which
/// <see cref="PasswordResetTokenProvider"/> makes. Identity checks no rule of a password and no character of a
/// user name here: the user name is the e-mail address, and the rules of an address and of a password are
/// checked in the application layer.
/// </summary>
internal sealed class AccountIdentitySetup :
        IConfigureOptions<IdentityOptions>,
        IConfigureOptions<PasswordHasherOptions>,
        IConfigureOptions<DataProtectionTokenProviderOptions>,
        IConfigureOptions<PasswordResetTokenProviderOptions>
{
    /// <summary>Initializes a new instance of the <see cref="AccountIdentitySetup"/> class.</summary>
    /// <param name="options">The numbers of the account store, bound from the settings.</param>
    public AccountIdentitySetup(IOptions<AccountStoreOptions> options)
    {
        _options = options;
    }

    /// <summary>
    /// Sets the rules of an account: one address has one account, a user name may hold any character, a
    /// password has no rule but a length of one, an account is locked after the configured number of failed
    /// sign-ins for the configured time, new accounts included, and the reset link comes from the provider named
    /// <see cref="PasswordResetTokenProvider.ProviderName"/>.
    /// </summary>
    /// <param name="options">The options of Identity to set.</param>
    public void Configure(IdentityOptions options)
    {
        AccountStoreOptions settings = _options.Value;
        options.User.RequireUniqueEmail = true;
        options.User.AllowedUserNameCharacters = string.Empty;
        TurnPasswordRulesOff(password: options.Password);
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = settings.LockoutMaxFailedAttempts;
        options.Lockout.DefaultLockoutTimeSpan = settings.LockoutDuration;
        options.Tokens.PasswordResetTokenProvider = PasswordResetTokenProvider.ProviderName;
    }

    /// <summary>
    /// Sets the iteration count of the password hash. The format stays Identity's version 3, which is PBKDF2
    /// with HMAC-SHA512.
    /// </summary>
    /// <param name="options">The options of Identity's password hasher to set.</param>
    public void Configure(PasswordHasherOptions options)
    {
        options.IterationCount = _options.Value.PasswordHashIterations;
    }

    /// <summary>Sets the lifetime of a verification link, on the options of Identity's default provider.</summary>
    /// <param name="options">The options of Identity's default token provider to set.</param>
    public void Configure(DataProtectionTokenProviderOptions options)
    {
        options.TokenLifespan = _options.Value.VerificationLinkLifetime;
    }

    /// <summary>
    /// Sets the lifetime of a reset link and the name of the protector of its provider, which differs from the
    /// name of the default provider.
    /// </summary>
    /// <param name="options">The options of the token provider of the reset link to set.</param>
    public void Configure(PasswordResetTokenProviderOptions options)
    {
        options.Name = PasswordResetTokenProvider.ProviderName;
        options.TokenLifespan = _options.Value.ResetLinkLifetime;
    }

    private const int LeastPasswordLength = 1;
    private const int LeastUniqueCharacters = 1;

    private readonly IOptions<AccountStoreOptions> _options;

    private static void TurnPasswordRulesOff(PasswordOptions password)
    {
        password.RequiredLength = LeastPasswordLength;
        password.RequiredUniqueChars = LeastUniqueCharacters;
        password.RequireDigit = false;
        password.RequireLowercase = false;
        password.RequireUppercase = false;
        password.RequireNonAlphanumeric = false;
    }
}
