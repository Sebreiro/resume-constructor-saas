using System;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>A section with a title of the person's own. It has no parent, and it may be empty.</summary>
public sealed class CustomSection : LibraryItem
{
    /// <summary>Gets the title of the section.</summary>
    public string Title { get; private set; }

    /// <summary>Initializes a new instance of the <see cref="CustomSection"/> class.</summary>
    /// <param name="seed">The id and the time of creation.</param>
    /// <param name="accountId">The id of the account that owns the custom section.</param>
    /// <param name="position">The place of the custom section among the custom sections.</param>
    /// <param name="values">The checked values.</param>
    internal CustomSection(ItemSeed seed, Guid accountId, int position, CustomSectionValues values)
            : base(
                    kind: LibraryItemKind.CustomSection,
                    seed: seed,
                    accountId: accountId,
                    parentId: null,
                    position: position)
    {
        Title = values.Title;
    }

    /// <summary>
    /// Gives the custom section other values and raises its version. The values it has change nothing.
    /// </summary>
    /// <param name="values">The checked values.</param>
    /// <returns>True when a value changed.</returns>
    internal bool Edit(CustomSectionValues values)
    {
        if (string.Equals(a: Title, b: values.Title, comparisonType: StringComparison.Ordinal))
        {
            return false;
        }

        Title = values.Title;
        RaiseVersion();
        return true;
    }

    [Obsolete(message: "For EF Core only.")]
    private CustomSection()
    {
        Title = string.Empty;
    }
}
