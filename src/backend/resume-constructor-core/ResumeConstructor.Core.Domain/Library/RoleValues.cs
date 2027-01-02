using ResumeConstructor.Core.Domain.Dates;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>The checked values of a role. They are made by <see cref="Check"/> only.</summary>
public sealed class RoleValues : ChildValues<Role, Job>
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
                field: LibraryField.Title,
                value: title,
                limit: LibraryLimits.MaxNameLength);
        if (string.IsNullOrWhiteSpace(value: start))
        {
            reader.Refuse(field: LibraryField.Start, kind: RuleKind.Required);
        }

        (PartialDate? startDate, PartialDate? endDate) = reader.ReadDates(
                startField: LibraryField.Start,
                start: start,
                endField: LibraryField.End,
                end: end);
        string? locationLine = reader.ReadOptional(
                field: LibraryField.Location,
                value: location,
                limit: LibraryLimits.MaxNameLength);
        return reader.Answer(values: new RoleValues(
                title: titleLine,
                start: startDate ?? _earliest,
                end: endDate,
                location: locationLine));
    }

    /// <inheritdoc/>
    internal override Role Make(ItemSeed seed, Job parent, int position)
    {
        return new Role(seed: seed, job: parent, position: position, values: this);
    }

    /// <inheritdoc/>
    internal override bool ApplyTo(Role item)
    {
        return item.Edit(values: this);
    }

    private static readonly PartialDate _earliest = new(year: PartialDate.MinYear, month: null);

    private RoleValues(string title, PartialDate start, PartialDate? end, string? location)
    {
        Title = title;
        Start = start;
        End = end;
        Location = location;
    }
}
