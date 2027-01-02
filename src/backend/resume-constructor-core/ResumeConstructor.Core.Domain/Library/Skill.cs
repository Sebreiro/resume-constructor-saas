using System;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>
/// A skill of the person, with no level and no rating. Its parent is always a <see cref="SkillGroup"/>.
/// </summary>
public sealed class Skill : LibraryItem
{
    /// <summary>Gets the name of the skill.</summary>
    public string Name { get; private set; }

    /// <summary>Initializes a new instance of the <see cref="Skill"/> class.</summary>
    /// <param name="seed">The id and the time of creation.</param>
    /// <param name="group">The group the skill stands under; it gives the owner.</param>
    /// <param name="position">The place of the skill among the skills of the group.</param>
    /// <param name="values">The checked values.</param>
    internal Skill(ItemSeed seed, SkillGroup group, int position, SkillValues values)
            : base(
                    kind: LibraryItemKind.Skill,
                    seed: seed,
                    accountId: group.AccountId,
                    parentId: group.Id,
                    position: position)
    {
        Name = values.Name;
    }

    /// <summary>Gives the skill other values and raises its version. The values it has change nothing.</summary>
    /// <param name="values">The checked values.</param>
    /// <returns>True when a value changed.</returns>
    internal bool Edit(SkillValues values)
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
    private Skill()
    {
        Name = string.Empty;
    }
}
