namespace ResumeConstructor.Core.API.Protection;

/// <summary>The limit of the sign-in route per client address.</summary>
internal static class SignInLimitPolicy
{
    /// <summary>The name under which a route takes the limit.</summary>
    internal const string Name = "sign-in";
}
