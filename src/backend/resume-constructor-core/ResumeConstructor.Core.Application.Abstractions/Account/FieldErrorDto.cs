namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// One broken rule of an account request: which field breaks which rule. It holds no sentence and never the
/// value of the field.
/// </summary>
public sealed class FieldErrorDto
{
    /// <summary>Initializes a new instance of the <see cref="FieldErrorDto"/> class.</summary>
    /// <param name="field">The field that breaks the rule.</param>
    /// <param name="kind">The rule the field breaks.</param>
    /// <param name="limit">
    /// The least or the greatest length the rule allows, when the rule has one; otherwise <see langword="null"/>.
    /// </param>
    public FieldErrorDto(AccountField field, FieldErrorKind kind, int? limit)
    {
        Field = field;
        Kind = kind;
        Limit = limit;
    }

    /// <summary>Gets the field that breaks the rule.</summary>
    public AccountField Field { get; private set; }

    /// <summary>Gets the rule the field breaks.</summary>
    public FieldErrorKind Kind { get; private set; }

    /// <summary>
    /// Gets the least or the greatest length the rule allows, when the rule has one; otherwise
    /// <see langword="null"/>.
    /// </summary>
    public int? Limit { get; private set; }
}
