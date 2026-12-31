namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>A field of an account request that a rule is checked on.</summary>
public enum AccountField
{
    /// <summary>Not a field. No field error has it; it only forces an explicit value.</summary>
    Unknown = 0,

    /// <summary>The e-mail address.</summary>
    Email = 1,

    /// <summary>The password.</summary>
    Password = 2,

    /// <summary>The acceptance of the terms of service and the privacy policy.</summary>
    AcceptsDocuments = 3,

    /// <summary>The code of the language.</summary>
    Language = 4,

    /// <summary>The new password of a request that sets one.</summary>
    NewPassword = 5,
}
