namespace ResumeConstructor.Core.API.Protection;

/// <summary>The limit of the forgot-password route per client address.</summary>
internal static class ForgotPasswordLimitPolicy
{
    /// <summary>The name under which a route takes the limit.</summary>
    internal const string Name = "forgot-password";
}
