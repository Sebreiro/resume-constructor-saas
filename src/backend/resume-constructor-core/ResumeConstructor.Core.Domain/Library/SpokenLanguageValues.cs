using System;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>The checked values of a spoken language. They are made by <see cref="Check"/> only.</summary>
public sealed class SpokenLanguageValues : RootValues<SpokenLanguage>
{
    /// <summary>Gets the name of the language, as it was typed. It is no language code.</summary>
    public string Name { get; }

    /// <summary>Gets how well the person knows the language.</summary>
    public LanguageLevel Level { get; }

    /// <summary>
    /// Puts the values of a spoken language into their stored form and checks them. A level that is missing and a
    /// number that is no level are refused alike, as invalid.
    /// </summary>
    /// <param name="name">The name of the language, which is required.</param>
    /// <param name="level">The level, which is required; nothing stands for a missing one.</param>
    /// <returns>The values, or every rule they broke.</returns>
    public static Checked<SpokenLanguageValues> Check(string? name, LanguageLevel? level)
    {
        var reader = new ValueReader();
        var values = new SpokenLanguageValues(
                name: reader.ReadRequired(
                        field: LibraryField.Name,
                        value: name,
                        limit: LibraryLimits.MaxNameLength),
                level: ReadLevel(reader: reader, level: level));
        return reader.Answer(values: values);
    }

    /// <inheritdoc/>
    internal override SpokenLanguage Make(ItemSeed seed, Guid accountId, int position)
    {
        return new SpokenLanguage(seed: seed, accountId: accountId, position: position, values: this);
    }

    /// <inheritdoc/>
    internal override bool ApplyTo(SpokenLanguage item)
    {
        return item.Edit(values: this);
    }

    private SpokenLanguageValues(string name, LanguageLevel level)
    {
        Name = name;
        Level = level;
    }

    private static LanguageLevel ReadLevel(ValueReader reader, LanguageLevel? level)
    {
        if (level is not LanguageLevel known || !Enum.IsDefined(value: known))
        {
            reader.Refuse(field: LibraryField.Level, kind: RuleKind.Invalid);
        }

        return level.GetValueOrDefault();
    }
}
