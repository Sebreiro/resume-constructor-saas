using System;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>A group of skills with a name of the person's own. It has no parent, and it may be empty.</summary>
public sealed class SkillGroup : LibraryItem
{
    /// <summary>Gets the name of the group.</summary>
    public string Name { get; private set; }

    /// <summary>Initializes a new instance of the <see cref="SkillGroup"/> class.</summary>
    /// <param name="seed">The id and the time of creation.</param>
    /// <param name="accountId">The id of the account that owns the skill group.</param>
    /// <param name="position">The place of the skill group among the skill groups.</param>
    /// <param name="values">The checked values.</param>
    internal SkillGroup(ItemSeed seed, Guid accountId, int position, SkillGroupValues values)
            : base(
                    kind: LibraryItemKind.SkillGroup,
                    seed: seed,
                    accountId: accountId,
                    parentId: null,
                    position: position)
    {
        Name = values.Name;
    }

    /// <summary>Gives the skill group other values and raises its version. The values it has change nothing.</summary>
    /// <param name="values">The checked values.</param>
    /// <returns>True when a value changed.</returns>
    internal bool Edit(SkillGroupValues values)
    {
        if (string.Equals(a: Name, b: values.Name, comparisonType: StringComparison.Ordinal))
        {
            return false;
        }

        Name = values.Name;
        RaiseVersion();
        return true;
    }

    [Obsolete(message: "For EF Core only.")]
    private SkillGroup()
    {
        Name = string.Empty;
    }
}
