using System;
using System.Collections.Generic;
using ResumeConstructor.Core.Domain.Dates;
using ResumeConstructor.Core.Domain.Text;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>The checked values of a project. They are made by <see cref="Check"/> only.</summary>
public sealed class ProjectValues : RootValues<Project>
{
    /// <summary>Gets the name of the project.</summary>
    public string Name { get; }

    /// <summary>Gets the address of a web page of the project, or nothing.</summary>
    public string? Link { get; }

    /// <summary>Gets the date the project started, or nothing when it is not known.</summary>
    public PartialDate? Start { get; }

    /// <summary>Gets the date the project ended. Nothing beside a start means that it still goes on.</summary>
    public PartialDate? End { get; }

    /// <summary>Gets the text about the project, or nothing.</summary>
    public FormattedText? Text { get; }

    /// <summary>
    /// Puts the values of a project into their stored form and checks them. Each date may be missing: an end alone
    /// means that the project was finished then, and a start alone that it still goes on. An end before the start is
    /// refused.
    /// </summary>
    /// <param name="name">The name, which is required.</param>
    /// <param name="link">The address of a web page, which may be left out.</param>
    /// <param name="start">The start as <c>YYYY-MM</c> or <c>YYYY</c>, which may be left out.</param>
    /// <param name="end">The end in the same form, which may be left out.</param>
    /// <param name="runs">
    /// The runs of the text, as they were typed; nothing stands for no list and for a missing run. The text may be left
    /// out.
    /// </param>
    /// <returns>The values, or every rule they broke.</returns>
    public static Checked<ProjectValues> Check(
            string? name,
            string? link,
            string? start,
            string? end,
            IReadOnlyList<TextRun?>? runs)
    {
        var reader = new ValueReader();
        string nameLine = reader.ReadRequired(
                field: LibraryField.Name,
                value: name,
                limit: LibraryLimits.MaxNameLength);
        string? address = reader.ReadOptionalWebAddress(field: LibraryField.Link, value: link);
        (PartialDate? startDate, PartialDate? endDate) = reader.ReadDates(
                startField: LibraryField.Start,
                start: start,
                endField: LibraryField.End,
                end: end);
        FormattedText? text = reader.ReadOptionalText(runs: runs);
        return reader.Answer(values: new ProjectValues(
                name: nameLine,
                link: address,
                start: startDate,
                end: endDate,
                text: text));
    }

    /// <inheritdoc/>
    internal override Project Make(ItemSeed seed, Guid accountId, int position)
    {
        return new Project(seed: seed, accountId: accountId, position: position, values: this);
    }

    /// <inheritdoc/>
    internal override bool ApplyTo(Project item)
    {
        return item.Edit(values: this);
    }

    private ProjectValues(string name, string? link, PartialDate? start, PartialDate? end, FormattedText? text)
    {
        Name = name;
        Link = link;
        Start = start;
        End = end;
        Text = text;
    }
}
