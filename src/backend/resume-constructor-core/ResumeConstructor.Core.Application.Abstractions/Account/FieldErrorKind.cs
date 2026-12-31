namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>Which rule a field of an account request breaks.</summary>
public enum FieldErrorKind
{
    /// <summary>Not a rule. No field error has it; it only forces an explicit value.</summary>
    Unknown = 0,

    /// <summary>The field is empty, or an acceptance that has to be given is not given.</summary>
    Required = 1,

    /// <summary>The field is not an e-mail address.</summary>
    InvalidEmail = 2,

    /// <summary>The field is shorter than the least length, which the field error carries as its limit.</summary>
    TooShort = 3,

    /// <summary>The field is longer than the greatest length, which the field error carries as its limit.</summary>
    TooLong = 4,

    /// <summary>The field holds a value that is not allowed, for a reason no other kind names.</summary>
    Invalid = 5,
}
