using ResumeConstructor.Core.Domain.Dates;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>The checked values of a role. They are made by <see cref="Check"/> only.</summary>
public sealed class RoleValues
{
    /// <summary>Gets the title of the role.</summary>
    public string Title { get; }

    /// <summary>Gets the date the role started.</summary>
    public PartialDate Start { get; }

    /// <summary>Gets the date the role ended, or nothing for a role the person still holds.</summary>
    public PartialDate? End { get; }

    /// <summary>Gets the place of work, or nothing.</summary>
    public string? Location { get; }

    /// <summary>
    /// Puts the values of a role into their stored form and checks them. An end before the start is refused; the
    /// two are compared by their years only when one of them has no month. A date in the future is accepted.
    /// </summary>
    /// <param name="title">The title, which is required.</param>
    /// <param name="start">The start as <c>YYYY-MM</c> or <c>YYYY</c>, which is required.</param>
    /// <param name="end">The end in the same form, or nothing for a role the person still holds.</param>
    /// <param name="location">The place of work, which may be left out.</param>
    /// <returns>The values, or every rule they broke.</returns>
    public static Checked<RoleValues> Check(string? title, string? start, string? end, string? location)
    {
        var reader = new ValueReader();
        string titleLine = reader.ReadRequired(
                field: LibraryField.RoleTitle,
                value: title,
                limit: LibraryLimits.MaxNameLength);
        PartialDate startDate = ReadStart(reader: reader, start: start);
        PartialDate? endDate = reader.ReadDate(field: LibraryField.RoleEnd, value: end);
        if (endDate is not null && endDate.IsBefore(other: startDate))
        {
            reader.Refuse(field: LibraryField.RoleEnd, kind: RuleKind.Invalid);
        }

        string? locationLine = reader.ReadOptional(
                field: LibraryField.RoleLocation,
                value: location,
                limit: LibraryLimits.MaxNameLength);
        return reader.Answer(values: new RoleValues(
                title: titleLine,
                start: startDate,
                end: endDate,
                location: locationLine));
    }

    private static readonly PartialDate _earliest = new(year: PartialDate.MinYear, month: null);

    private RoleValues(string title, PartialDate start, PartialDate? end, string? location)
    {
        Title = title;
        Start = start;
        End = end;
        Location = location;
    }

    private static PartialDate ReadStart(ValueReader reader, string? start)
    {
        if (string.IsNullOrWhiteSpace(value: start))
        {
            reader.Refuse(field: LibraryField.RoleStart, kind: RuleKind.Required);
        }

        return reader.ReadDate(field: LibraryField.RoleStart, value: start) ?? _earliest;
    }
}
