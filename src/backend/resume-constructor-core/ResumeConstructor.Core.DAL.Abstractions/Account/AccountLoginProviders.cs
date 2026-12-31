namespace ResumeConstructor.Core.DAL.Abstractions.Account;

/// <summary>
/// The names of the identity providers an account can be linked to. A name is the value that is stored with a
/// link, so it never changes once a link was stored under it.
/// </summary>
public static class AccountLoginProviders
{
    /// <summary>The name of Google as an identity provider.</summary>
    public const string Google = "Google";
}
