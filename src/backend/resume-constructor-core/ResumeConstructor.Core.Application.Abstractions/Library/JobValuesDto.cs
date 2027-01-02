namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>The values of a job as a user typed them. Nothing in them is checked yet.</summary>
public sealed class JobValuesDto
{
    /// <summary>Initializes a new instance of the <see cref="JobValuesDto"/> class.</summary>
    /// <param name="company">The name of the company, which is required.</param>
    /// <param name="description">The description of the company, which may be left out.</param>
    public JobValuesDto(string? company, string? description)
    {
        Company = company;
        Description = description;
    }

    /// <summary>Gets the name of the company, which is required.</summary>
    public string? Company { get; private set; }

    /// <summary>Gets the description of the company, which may be left out.</summary>
    public string? Description { get; private set; }
}
