using ResumeConstructor.Core.Application.Abstractions.Account;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>
/// One broken rule of a library request: which member breaks which rule. It holds no sentence and never the value
/// of the member.
/// </summary>
public sealed class LibraryFieldErrorDto
{
    /// <summary>Initializes a new instance of the <see cref="LibraryFieldErrorDto"/> class.</summary>
    /// <param name="path">
    /// The path of the member in the request, with a dot before a nested member, such as <c>role.title</c>.
    /// </param>
    /// <param name="kind">The rule the member breaks.</param>
    /// <param name="limit">The greatest length the rule allows, when the rule has one; otherwise nothing.</param>
    public LibraryFieldErrorDto(string path, FieldErrorKind kind, int? limit)
    {
        Path = path;
        Kind = kind;
        Limit = limit;
    }

    /// <summary>
    /// Gets the path of the member in the request, with a dot before a nested member, such as <c>role.title</c>.
    /// </summary>
    public string Path { get; private set; }

    /// <summary>Gets the rule the member breaks.</summary>
    public FieldErrorKind Kind { get; private set; }

    /// <summary>Gets the greatest length the rule allows, when the rule has one; otherwise nothing.</summary>
    public int? Limit { get; private set; }
}
