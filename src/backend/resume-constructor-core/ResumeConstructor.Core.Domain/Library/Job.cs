using System;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>
/// A company the person worked for. It has no parent, and it always has at least one <see cref="Role"/>.
/// </summary>
public sealed class Job : LibraryItem
{
    /// <summary>Gets the name of the company.</summary>
    public string Company { get; private set; }

    /// <summary>Gets the description of the company in one line, or nothing.</summary>
    public string? Description { get; private set; }

    /// <summary>Initializes a new instance of the <see cref="Job"/> class.</summary>
    /// <param name="seed">The id and the time of creation.</param>
    /// <param name="accountId">The id of the account that owns the job.</param>
    /// <param name="position">The place of the job among the jobs.</param>
    /// <param name="values">The checked values.</param>
    internal Job(ItemSeed seed, Guid accountId, int position, JobValues values)
            : base(kind: LibraryItemKind.Job, seed: seed, accountId: accountId, parentId: null, position: position)
    {
        Company = values.Company;
        Description = values.Description;
    }

    /// <summary>Gives the job other values and raises its version. The values it already has change nothing.</summary>
    /// <param name="values">The checked values.</param>
    /// <returns>True when a value changed.</returns>
    internal bool Edit(JobValues values)
    {
        if (string.Equals(a: Company, b: values.Company, comparisonType: StringComparison.Ordinal)
                && string.Equals(a: Description, b: values.Description, comparisonType: StringComparison.Ordinal))
        {
            return false;
        }

        Company = values.Company;
        Description = values.Description;
        RaiseVersion();
        return true;
    }

    [Obsolete(message: "For EF Core only.")]
    private Job()
    {
        Company = string.Empty;
    }
}
