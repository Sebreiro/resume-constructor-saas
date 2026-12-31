using Microsoft.AspNetCore.Identity;

namespace ResumeConstructor.Core.DAL.Accounts;

/// <summary>
/// The options of the token provider of the reset link. They are a type of their own, so the reset link gets a
/// lifetime of its own: the options of Identity's default token provider hold the lifetime of the verification
/// link. <see cref="AccountIdentitySetup"/> sets the values from the settings.
/// </summary>
internal sealed class PasswordResetTokenProviderOptions : DataProtectionTokenProviderOptions
{
}
