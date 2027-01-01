namespace ResumeConstructor.Core.Domain.Library;

/// <summary>The rule a value broke. The numbers are not stored.</summary>
public enum RuleKind
{
    /// <summary>The value is missing, or it holds white space only.</summary>
    Required,

    /// <summary>The value is no e-mail address.</summary>
    InvalidEmail,

    /// <summary>The value is longer than its limit, which the violation names.</summary>
    TooLong,

    /// <summary>The value is not allowed for another reason.</summary>
    Invalid,
}
