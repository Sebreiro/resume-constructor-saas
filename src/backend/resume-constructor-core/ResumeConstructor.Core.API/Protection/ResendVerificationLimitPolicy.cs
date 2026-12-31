namespace ResumeConstructor.Core.API.Protection;

/// <summary>The limit of the route that sends the verification e-mail again per client address.</summary>
internal static class ResendVerificationLimitPolicy
{
    /// <summary>The name under which a route takes the limit.</summary>
    internal const string Name = "resend-verification";
}
