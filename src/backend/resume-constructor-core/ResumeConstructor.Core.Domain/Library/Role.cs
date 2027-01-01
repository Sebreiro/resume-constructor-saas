using System;
using ResumeConstructor.Core.Domain.Dates;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>A position the person held inside a job. Its parent is always a <see cref="Job"/>.</summary>
public sealed class Role : LibraryItem
{
    /// <summary>Gets the title of the role.</summary>
    public string Title { get; private set; }

    /// <summary>Gets the date the role started.</summary>
    public PartialDate Start { get; private set; }

    /// <summary>Gets the date the role ended, or nothing for a role the person still holds.</summary>
    public PartialDate? End { get; private set; }

    /// <summary>Gets the place of work, or nothing.</summary>
    public string? Location { get; private set; }

    /// <summary>Initializes a new instance of the <see cref="Role"/> class.</summary>
    /// <param name="seed">The id and the time of creation.</param>
    /// <param name="job">The job the role stands under; it gives the owner.</param>
    /// <param name="position">The place of the role among the roles of the job.</param>
    /// <param name="values">The checked values.</param>
    internal Role(ItemSeed seed, Job job, int position, RoleValues values)
            : base(
                    kind: LibraryItemKind.Role,
                    seed: seed,
                    accountId: job.AccountId,
                    parentId: job.Id,
                    position: position)
    {
        Title = values.Title;
        Start = values.Start;
        End = values.End;
        Location = values.Location;
    }

    /// <summary>Gives the role other values and raises its version. The values it already has change nothing.</summary>
    /// <param name="values">The checked values.</param>
    /// <returns>True when a value changed.</returns>
    internal bool Edit(RoleValues values)
    {
        if (string.Equals(a: Title, b: values.Title, comparisonType: StringComparison.Ordinal)
                && Start == values.Start
                && End == values.End
                && string.Equals(a: Location, b: values.Location, comparisonType: StringComparison.Ordinal))
        {
            return false;
        }

        Title = values.Title;
        Start = values.Start;
        End = values.End;
        Location = values.Location;
        RaiseVersion();
        return true;
    }

    [Obsolete(message: "For EF Core only.")]
    private Role()
    {
        Title = string.Empty;
        Start = new PartialDate(year: PartialDate.MinYear, month: null);
    }
}
