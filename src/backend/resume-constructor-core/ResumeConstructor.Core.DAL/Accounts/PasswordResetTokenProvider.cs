using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.DAL.Accounts;

/// <summary>
/// The token provider of the reset link. It is Identity's Data Protection token provider with options of its
/// own, <see cref="PasswordResetTokenProviderOptions"/>, so a reset link lives as long as its own setting says
/// and not as long as a verification link. Identity uses it for the reset link because
/// <see cref="AccountIdentitySetup"/> names it there.
/// </summary>
internal sealed class PasswordResetTokenProvider : DataProtectorTokenProvider<Account>
{
    /// <summary>Initializes a new instance of the <see cref="PasswordResetTokenProvider"/> class.</summary>
    /// <param name="dataProtectionProvider">The provider of the protector that seals a token.</param>
    /// <param name="options">The options of this provider, which hold the lifetime of a reset link.</param>
    /// <param name="logger">The logger of Identity's Data Protection token provider.</param>
    public PasswordResetTokenProvider(
            IDataProtectionProvider dataProtectionProvider,
            IOptions<PasswordResetTokenProviderOptions> options,
            ILogger<DataProtectorTokenProvider<Account>> logger)
            : base(dataProtectionProvider: dataProtectionProvider, options: options, logger: logger)
    {
    }

    /// <summary>
    /// The name under which the provider is registered with Identity. It is also the name of the provider's
    /// protector, so a reset token is sealed for another purpose than a verification token. Changing it makes
    /// every reset link that was sent unreadable.
    /// </summary>
    internal const string ProviderName = "PasswordReset";
}
