namespace ResumeConstructor.Core.Domain.Library;

/// <summary>The answer of one change of a library.</summary>
public sealed class LibraryChangeResult
{
    /// <summary>Gets what the change came to.</summary>
    public LibraryChangeOutcome Outcome { get; }

    /// <summary>
    /// Gets a value indicating whether anything in the library is different now. It is false for a refusal, and for
    /// a change that asked for what the library already held.
    /// </summary>
    public bool HasChanged { get; }

    /// <summary>
    /// Gets the item that was added, edited or deleted, or nothing for a refusal, an order and a profile. What
    /// stands under the item, such as the first role of a new job, and the saved profile are read from
    /// <see cref="Library"/>.
    /// </summary>
    public LibraryItem? Item { get; }

    /// <summary>Gets the library the change was asked of, as it is after the change.</summary>
    public UserLibrary Library { get; }

    /// <summary>Initializes a new instance of the <see cref="LibraryChangeResult"/> class.</summary>
    /// <param name="library">The library the change was asked of.</param>
    /// <param name="outcome">What the change came to.</param>
    /// <param name="hasChanged">Whether anything is different now.</param>
    /// <param name="item">The item that was added, edited or deleted, if any.</param>
    internal LibraryChangeResult(
            UserLibrary library,
            LibraryChangeOutcome outcome,
            bool hasChanged,
            LibraryItem? item)
    {
        Library = library;
        Outcome = outcome;
        HasChanged = hasChanged;
        Item = item;
    }
}
