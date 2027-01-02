using System;
using ResumeConstructor.Core.Domain.Dates;
using ResumeConstructor.Core.Domain.Text;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>An education the person finished or is in. It has no parent.</summary>
public sealed class Education : LibraryItem
{
    /// <summary>Gets what the person studied, or the degree they got.</summary>
    public string Qualification { get; private set; }

    /// <summary>Gets the place of learning.</summary>
    public string Institution { get; private set; }

    /// <summary>Gets the place of the institution, or nothing.</summary>
    public string? Location { get; private set; }

    /// <summary>Gets the date the education started, or nothing when it is not known.</summary>
    public PartialDate? Start { get; private set; }

    /// <summary>Gets the date the education ended. Nothing beside a start means that it still goes on.</summary>
    public PartialDate? End { get; private set; }

    /// <summary>Gets the text about the education, such as a grade or a thesis, or nothing.</summary>
    public FormattedText? Text { get; private set; }

    /// <summary>Initializes a new instance of the <see cref="Education"/> class.</summary>
    /// <param name="seed">The id and the time of creation.</param>
    /// <param name="accountId">The id of the account that owns the education entry.</param>
    /// <param name="position">The place of the education entry among the education entries.</param>
    /// <param name="values">The checked values.</param>
    internal Education(ItemSeed seed, Guid accountId, int position, EducationValues values)
            : base(
                    kind: LibraryItemKind.Education,
                    seed: seed,
                    accountId: accountId,
                    parentId: null,
                    position: position)
    {
        Qualification = values.Qualification;
        Institution = values.Institution;
        Location = values.Location;
        Start = values.Start;
        End = values.End;
        Text = values.Text;
    }

    /// <summary>
    /// Gives the education entry other values and raises its version. The values it has change nothing.
    /// </summary>
    /// <param name="values">The checked values.</param>
    /// <returns>True when a value changed.</returns>
    internal bool Edit(EducationValues values)
    {
        if (string.Equals(a: Qualification, b: values.Qualification, comparisonType: StringComparison.Ordinal)
                && string.Equals(a: Institution, b: values.Institution, comparisonType: StringComparison.Ordinal)
                && string.Equals(a: Location, b: values.Location, comparisonType: StringComparison.Ordinal)
                && Start == values.Start
                && End == values.End
                && Equals(objA: Text, objB: values.Text))
        {
            return false;
        }

        Qualification = values.Qualification;
        Institution = values.Institution;
        Location = values.Location;
        Start = values.Start;
        End = values.End;
        Text = values.Text;
        RaiseVersion();
        return true;
    }

    [Obsolete(message: "For EF Core only.")]
    private Education()
    {
        Qualification = string.Empty;
        Institution = string.Empty;
    }
}
