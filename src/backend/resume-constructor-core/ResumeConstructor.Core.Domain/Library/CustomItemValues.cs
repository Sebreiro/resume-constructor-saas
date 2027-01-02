using System.Collections.Generic;
using ResumeConstructor.Core.Domain.Dates;
using ResumeConstructor.Core.Domain.Text;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>The checked values of a custom item. They are made by <see cref="Check"/> only.</summary>
public sealed class CustomItemValues : ChildValues<CustomItem, CustomSection>
{
    /// <summary>Gets the title of the item.</summary>
    public string Title { get; }

    /// <summary>Gets a second line under the title, such as an organisation or a place, or nothing.</summary>
    public string? Subtitle { get; }

    /// <summary>Gets the date the item started, or nothing when it is not known.</summary>
    public PartialDate? Start { get; }

    /// <summary>Gets the date the item ended. Nothing beside a start means that it still goes on.</summary>
    public PartialDate? End { get; }

    /// <summary>Gets the text of the item, or nothing.</summary>
    public FormattedText? Text { get; }

    /// <summary>
    /// Puts the values of a custom item into their stored form and checks them. Each date may be missing: an end alone
    /// means that it was finished then, and a start alone that it still goes on. An end before the start is refused.
    /// </summary>
    /// <param name="title">The title, which is required.</param>
    /// <param name="subtitle">The subtitle, which may be left out.</param>
    /// <param name="start">The start as <c>YYYY-MM</c> or <c>YYYY</c>, which may be left out.</param>
    /// <param name="end">The end in the same form, which may be left out.</param>
    /// <param name="runs">
    /// The runs of the text, as they were typed; nothing stands for no list and for a missing run. The text may be left
    /// out.
    /// </param>
    /// <returns>The values, or every rule they broke.</returns>
    public static Checked<CustomItemValues> Check(
            string? title,
            string? subtitle,
            string? start,
            string? end,
            IReadOnlyList<TextRun?>? runs)
    {
        var reader = new ValueReader();
        string titleLine = reader.ReadRequired(
                field: LibraryField.Title,
                value: title,
                limit: LibraryLimits.MaxNameLength);
        string? subtitleLine = reader.ReadOptional(
                field: LibraryField.Subtitle,
                value: subtitle,
                limit: LibraryLimits.MaxNameLength);
        (PartialDate? startDate, PartialDate? endDate) = reader.ReadDates(
                startField: LibraryField.Start,
                start: start,
                endField: LibraryField.End,
                end: end);
        FormattedText? text = reader.ReadOptionalText(runs: runs);
        return reader.Answer(values: new CustomItemValues(
                title: titleLine,
                subtitle: subtitleLine,
                start: startDate,
                end: endDate,
                text: text));
    }

    /// <inheritdoc/>
    internal override CustomItem Make(ItemSeed seed, CustomSection parent, int position)
    {
        return new CustomItem(seed: seed, section: parent, position: position, values: this);
    }

    /// <inheritdoc/>
    internal override bool ApplyTo(CustomItem item)
    {
        return item.Edit(values: this);
    }

    private CustomItemValues(string title, string? subtitle, PartialDate? start, PartialDate? end, FormattedText? text)
    {
        Title = title;
        Subtitle = subtitle;
        Start = start;
        End = end;
        Text = text;
    }
}
