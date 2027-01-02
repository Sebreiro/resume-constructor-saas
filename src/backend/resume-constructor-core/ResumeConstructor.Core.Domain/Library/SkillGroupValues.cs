using System;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>The checked values of a skill group. They are made by <see cref="Check"/> only.</summary>
public sealed class SkillGroupValues : RootValues<SkillGroup>
{
    /// <summary>Gets the name of the group.</summary>
    public string Name { get; }

    /// <summary>Puts the values of a skill group into their stored form and checks them.</summary>
    /// <param name="name">The name, which is required.</param>
    /// <returns>The values, or every rule they broke.</returns>
    public static Checked<SkillGroupValues> Check(string? name)
    {
        var reader = new ValueReader();
        var values = new SkillGroupValues(name: reader.ReadRequired(
                field: LibraryField.Name,
                value: name,
                limit: LibraryLimits.MaxNameLength));
        return reader.Answer(values: values);
    }

    /// <inheritdoc/>
    internal override SkillGroup Make(ItemSeed seed, Guid accountId, int position)
    {
        return new SkillGroup(seed: seed, accountId: accountId, position: position, values: this);
    }

    /// <inheritdoc/>
    internal override bool ApplyTo(SkillGroup item)
    {
        return item.Edit(values: this);
    }

    private SkillGroupValues(string name)
    {
        Name = name;
    }
}
