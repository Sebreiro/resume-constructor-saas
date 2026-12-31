namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>How a change of the language of an account ended.</summary>
public enum SetLanguageOutcome
{
    /// <summary>Not an outcome. No change ends with it; it only forces an explicit value.</summary>
    Unknown = 0,

    /// <summary>The language code was stored for the account.</summary>
    Changed = 1,

    /// <summary>The text is not shaped like a language code; the result names the field. Nothing was stored.</summary>
    Invalid = 2,

    /// <summary>No account has the id, so nothing was stored.</summary>
    AccountMissing = 3,
}
