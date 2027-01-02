using System;
using System.Collections.Generic;
using ResumeConstructor.Core.Domain.Dates;
using ResumeConstructor.Core.Domain.Text;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>The checked values of an education entry. They are made by <see cref="Check"/> only.</summary>
public sealed class EducationValues : RootValues<Education>
{
    /// <summary>Gets what the person studied, or the degree they got.</summary>
    public string Qualification { get; }

    /// <summary>Gets the place of learning.</summary>
    public string Institution { get; }

    /// <summary>Gets the place of the institution, or nothing.</summary>
    public string? Location { get; }

    /// <summary>Gets the date the education started, or nothing when it is not known.</summary>
    public PartialDate? Start { get; }

    /// <summary>Gets the date the education ended. Nothing beside a start means that it still goes on.</summary>
    public PartialDate? End { get; }

    /// <summary>Gets the text about the education, such as a grade or a thesis, or nothing.</summary>
    public FormattedText? Text { get; }

    /// <summary>
    /// Puts the values of an education entry into their stored form and checks them. Each date may be missing: an end
    /// alone means that the education was finished then, and a start alone that it still goes on. An end before the
    /// start is refused.
    /// </summary>
    /// <param name="qualification">The qualification, which is required.</param>
    /// <param name="institution">The institution, which is required.</param>
    /// <param name="location">The location, which may be left out.</param>
    /// <param name="start">The start as <c>YYYY-MM</c> or <c>YYYY</c>, which may be left out.</param>
    /// <param name="end">The end in the same form, which may be left out.</param>
    /// <param name="runs">
    /// The runs of the text, as they were typed; nothing stands for no list and for a missing run. The text may be left
    /// out.
    /// </param>
    /// <returns>The values, or every rule they broke.</returns>
    public static Checked<EducationValues> Check(
            string? qualification,
            string? institution,
            string? location,
            string? start,
            string? end,
            IReadOnlyList<TextRun?>? runs)
    {
        var reader = new ValueReader();
        string qualificationLine = reader.ReadRequired(
                field: LibraryField.Qualification,
                value: qualification,
                limit: LibraryLimits.MaxNameLength);
        string institutionLine = reader.ReadRequired(
                field: LibraryField.Institution,
                value: institution,
                limit: LibraryLimits.MaxNameLength);
        string? locationLine = reader.ReadOptional(
                field: LibraryField.Location,
                value: location,
                limit: LibraryLimits.MaxNameLength);
        (PartialDate? startDate, PartialDate? endDate) = reader.ReadDates(
                startField: LibraryField.Start,
                start: start,
                endField: LibraryField.End,
                end: end);
        FormattedText? text = reader.ReadOptionalText(runs: runs);
        return reader.Answer(values: new EducationValues(
                qualification: qualificationLine,
                institution: institutionLine,
                location: locationLine,
                start: startDate,
                end: endDate,
                text: text));
    }

    /// <inheritdoc/>
    internal override Education Make(ItemSeed seed, Guid accountId, int position)
    {
        return new Education(seed: seed, accountId: accountId, position: position, values: this);
    }

    /// <inheritdoc/>
    internal override bool ApplyTo(Education item)
    {
        return item.Edit(values: this);
    }

    private EducationValues(
            string qualification,
            string institution,
            string? location,
            PartialDate? start,
            PartialDate? end,
            FormattedText? text)
    {
        Qualification = qualification;
        Institution = institution;
        Location = location;
        Start = start;
        End = end;
        Text = text;
    }
}
