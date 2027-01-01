namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>How the start of a sign-in with Google ended.</summary>
public enum GoogleStartOutcome
{
    /// <summary>Not an outcome. No start ends with it; it only forces an explicit value.</summary>
    Unknown = 0,

    /// <summary>The sign-in was started: the result holds the address to go to and the values of the sign-in.</summary>
    Started = 1,

    /// <summary>The identity provider could not be reached, so there is no address to go to.</summary>
    ProviderUnavailable = 2,
}
