using System;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>The checked values of a custom section. They are made by <see cref="Check"/> only.</summary>
public sealed class CustomSectionValues : RootValues<CustomSection>
{
    /// <summary>Gets the title of the section.</summary>
    public string Title { get; }

    /// <summary>Puts the values of a custom section into their stored form and checks them.</summary>
    /// <param name="title">The title, which is required.</param>
    /// <returns>The values, or every rule they broke.</returns>
    public static Checked<CustomSectionValues> Check(string? title)
    {
        var reader = new ValueReader();
        var values = new CustomSectionValues(title: reader.ReadRequired(
                field: LibraryField.Title,
                value: title,
                limit: LibraryLimits.MaxNameLength));
        return reader.Answer(values: values);
    }

    /// <inheritdoc/>
    internal override CustomSection Make(ItemSeed seed, Guid accountId, int position)
    {
        return new CustomSection(seed: seed, accountId: accountId, position: position, values: this);
    }

    /// <inheritdoc/>
    internal override bool ApplyTo(CustomSection item)
    {
        return item.Edit(values: this);
    }

    private CustomSectionValues(string title)
    {
        Title = title;
    }
}
