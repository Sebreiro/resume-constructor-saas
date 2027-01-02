namespace ResumeConstructor.Core.Domain.Library;

/// <summary>
/// The checked values of a job. They are made by <see cref="Check"/> only. They edit a job and do not add one: a job
/// always has a role, so <see cref="UserLibrary.AddJob"/> takes the values of both.
/// </summary>
public sealed class JobValues : ItemValues<Job>
{
    /// <summary>Gets the name of the company.</summary>
    public string Company { get; }

    /// <summary>Gets the description of the company in one line, or nothing.</summary>
    public string? Description { get; }

    /// <summary>Puts the values of a job into their stored form and checks them.</summary>
    /// <param name="company">The name of the company, which is required.</param>
    /// <param name="description">The description of the company, which may be left out.</param>
    /// <returns>The values, or every rule they broke.</returns>
    public static Checked<JobValues> Check(string? company, string? description)
    {
        var reader = new ValueReader();
        var values = new JobValues(
                company: reader.ReadRequired(
                        field: LibraryField.Company,
                        value: company,
                        limit: LibraryLimits.MaxNameLength),
                description: reader.ReadOptional(
                        field: LibraryField.JobDescription,
                        value: description,
                        limit: LibraryLimits.MaxDescriptionLength));
        return reader.Answer(values: values);
    }

    /// <inheritdoc/>
    internal override bool ApplyTo(Job item)
    {
        return item.Edit(values: this);
    }

    private JobValues(string company, string? description)
    {
        Company = company;
        Description = description;
    }
}
