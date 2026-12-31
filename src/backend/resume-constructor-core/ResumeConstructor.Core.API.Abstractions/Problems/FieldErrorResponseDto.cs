namespace ResumeConstructor.Core.API.Abstractions.Problems;

/// <summary>
/// One item of the member <c>errors</c> of an error answer: which field of the request breaks which rule. It
/// holds codes and a number, and no sentence, so a client shows its own text.
/// </summary>
public sealed class FieldErrorResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="FieldErrorResponseDto"/> class.</summary>
    /// <param name="field">The name of the member of the request body, as it is written in JSON.</param>
    /// <param name="code">The rule the field breaks.</param>
    /// <param name="limit">
    /// The least or the greatest length the rule allows, when the rule has one; otherwise <see langword="null"/>.
    /// </param>
    public FieldErrorResponseDto(string field, FieldErrorCode code, int? limit)
    {
        Field = field;
        Code = code;
        Limit = limit;
    }

    /// <summary>Gets the name of the member of the request body, as it is written in JSON.</summary>
    public string Field { get; private set; }

    /// <summary>Gets the rule the field breaks.</summary>
    public FieldErrorCode Code { get; private set; }

    /// <summary>
    /// Gets the least or the greatest length the rule allows, when the rule has one; otherwise
    /// <see langword="null"/>, and the member is left out of the answer.
    /// </summary>
    public int? Limit { get; private set; }
}
