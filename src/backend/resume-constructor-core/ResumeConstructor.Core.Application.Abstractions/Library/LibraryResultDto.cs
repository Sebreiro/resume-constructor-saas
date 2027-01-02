using System.Collections.Generic;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>
/// How a use case of the library or of a resume ended, with what it read or stored, or with the broken rules.
/// </summary>
/// <typeparam name="T">The type of what the use case answers.</typeparam>
public sealed class LibraryResultDto<T>
        where T : class
{
    /// <summary>Initializes a new instance of the <see cref="LibraryResultDto{T}"/> class.</summary>
    /// <param name="outcome">How the use case ended.</param>
    /// <param name="item">
    /// What was read, added or edited, as it is stored; nothing for a deletion, an order of the library and every
    /// outcome but <see cref="LibraryOutcome.Done"/>.
    /// </param>
    /// <param name="errors">
    /// The broken rules when the outcome is <see cref="LibraryOutcome.Invalid"/>; otherwise an empty list.
    /// </param>
    public LibraryResultDto(LibraryOutcome outcome, T? item, IReadOnlyList<LibraryFieldErrorDto> errors)
    {
        Outcome = outcome;
        Item = item;
        Errors = errors;
    }

    /// <summary>Gets how the use case ended.</summary>
    public LibraryOutcome Outcome { get; private set; }

    /// <summary>
    /// Gets what was read, added or edited, as it is stored; nothing for a deletion, an order of the library and every
    /// outcome but <see cref="LibraryOutcome.Done"/>.
    /// </summary>
    public T? Item { get; private set; }

    /// <summary>
    /// Gets the broken rules when the outcome is <see cref="LibraryOutcome.Invalid"/>; otherwise an empty list.
    /// </summary>
    public IReadOnlyList<LibraryFieldErrorDto> Errors { get; private set; }
}
