namespace ResumeConstructor.Core.Domain.Library;

/// <summary>The checked values of a skill. They are made by <see cref="Check"/> only.</summary>
public sealed class SkillValues : ChildValues<Skill, SkillGroup>
{
    /// <summary>Gets the name of the skill.</summary>
    public string Name { get; }

    /// <summary>Puts the values of a skill into their stored form and checks them.</summary>
    /// <param name="name">The name, which is required.</param>
    /// <returns>The values, or every rule they broke.</returns>
    public static Checked<SkillValues> Check(string? name)
    {
        var reader = new ValueReader();
        var values = new SkillValues(name: reader.ReadRequired(
                field: LibraryField.Name,
                value: name,
                limit: LibraryLimits.MaxNameLength));
        return reader.Answer(values: values);
    }

    /// <inheritdoc/>
    internal override Skill Make(ItemSeed seed, SkillGroup parent, int position)
    {
        return new Skill(seed: seed, group: parent, position: position, values: this);
    }

    /// <inheritdoc/>
    internal override bool ApplyTo(Skill item)
    {
        return item.Edit(values: this);
    }

    private SkillValues(string name)
    {
        Name = name;
    }
}
