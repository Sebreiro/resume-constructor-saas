using System;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>A language the person speaks, with its level. It has no parent.</summary>
public sealed class SpokenLanguage : LibraryItem
{
    /// <summary>Gets the name of the language, as it was typed. It is no language code.</summary>
    public string Name { get; private set; }

    /// <summary>Gets how well the person knows the language.</summary>
    public LanguageLevel Level { get; private set; }

    /// <summary>Initializes a new instance of the <see cref="SpokenLanguage"/> class.</summary>
    /// <param name="seed">The id and the time of creation.</param>
    /// <param name="accountId">The id of the account that owns the spoken language.</param>
    /// <param name="position">The place of the spoken language among the spoken languages.</param>
    /// <param name="values">The checked values.</param>
    internal SpokenLanguage(ItemSeed seed, Guid accountId, int position, SpokenLanguageValues values)
            : base(
                    kind: LibraryItemKind.SpokenLanguage,
                    seed: seed,
                    accountId: accountId,
                    parentId: null,
                    position: position)
    {
        Name = values.Name;
        Level = values.Level;
    }

    /// <summary>Gives the language other values and raises its version. The values it has change nothing.</summary>
    /// <param name="values">The checked values.</param>
    /// <returns>True when a value changed.</returns>
    internal bool Edit(SpokenLanguageValues values)
    {
        if (string.Equals(a: Name, b: values.Name, comparisonType: StringComparison.Ordinal)
                && Level == values.Level)
        {
            return false;
        }

        Name = values.Name;
        Level = values.Level;
        RaiseVersion();
        return true;
    }

    [Obsolete(message: "For EF Core only.")]
    private SpokenLanguage()
    {
        Name = string.Empty;
    }
}
