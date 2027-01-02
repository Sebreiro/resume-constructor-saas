using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.Domain.Resumes;

/// <summary>
/// The checked name of a resume. It is made by <see cref="Check"/> only. Two resumes may have the same name.
/// </summary>
public sealed class ResumeNameValues
{
    /// <summary>Gets the name of the resume.</summary>
    public string Name { get; }

    /// <summary>Puts the name of a resume into its stored form and checks it.</summary>
    /// <param name="name">The name, which is required.</param>
    /// <returns>The name, or the rule it broke.</returns>
    public static Checked<ResumeNameValues> Check(string? name)
    {
        var reader = new ValueReader();
        var values = new ResumeNameValues(name: reader.ReadRequired(
                field: LibraryField.Name,
                value: name,
                limit: ResumeLimits.MaxNameLength));
        return reader.Answer(values: values);
    }

    private ResumeNameValues(string name)
    {
        Name = name;
    }
}
