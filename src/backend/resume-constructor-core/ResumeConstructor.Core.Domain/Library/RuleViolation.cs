namespace ResumeConstructor.Core.Domain.Library;

/// <summary>One broken rule: the field, what is wrong with it, and the limit it passed when it is too long.</summary>
public sealed record RuleViolation
{
    /// <summary>Creates a violation.</summary>
    /// <param name="field">The field whose value broke the rule.</param>
    /// <param name="kind">The rule that is broken.</param>
    /// <param name="limit">The limit of a value that is too long, or nothing for every other rule.</param>
    public RuleViolation(LibraryField field, RuleKind kind, int? limit)
    {
        Field = field;
        Kind = kind;
        Limit = limit;
    }

    /// <summary>Gets the field whose value broke the rule.</summary>
    public LibraryField Field { get; }

    /// <summary>Gets the rule that is broken.</summary>
    public RuleKind Kind { get; }

    /// <summary>Gets the limit of a value that is too long, or nothing for every other rule.</summary>
    public int? Limit { get; }
}
