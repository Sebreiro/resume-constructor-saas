using System;
using ResumeConstructor.Core.Domain.Dates;
using ResumeConstructor.Core.Domain.Text;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>A project of the person. It has no parent.</summary>
public sealed class Project : LibraryItem
{
    /// <summary>Gets the name of the project.</summary>
    public string Name { get; private set; }

    /// <summary>Gets the address of a web page of the project, or nothing.</summary>
    public string? Link { get; private set; }

    /// <summary>Gets the date the project started, or nothing when it is not known.</summary>
    public PartialDate? Start { get; private set; }

    /// <summary>Gets the date the project ended. Nothing beside a start means that it still goes on.</summary>
    public PartialDate? End { get; private set; }

    /// <summary>Gets the text about the project, or nothing.</summary>
    public FormattedText? Text { get; private set; }

    /// <summary>Initializes a new instance of the <see cref="Project"/> class.</summary>
    /// <param name="seed">The id and the time of creation.</param>
    /// <param name="accountId">The id of the account that owns the project.</param>
    /// <param name="position">The place of the project among the projects.</param>
    /// <param name="values">The checked values.</param>
    internal Project(ItemSeed seed, Guid accountId, int position, ProjectValues values)
            : base(kind: LibraryItemKind.Project, seed: seed, accountId: accountId, parentId: null, position: position)
    {
        Name = values.Name;
        Link = values.Link;
        Start = values.Start;
        End = values.End;
        Text = values.Text;
    }

    /// <summary>Gives the project other values and raises its version. The values it has change nothing.</summary>
    /// <param name="values">The checked values.</param>
    /// <returns>True when a value changed.</returns>
    internal bool Edit(ProjectValues values)
    {
        if (string.Equals(a: Name, b: values.Name, comparisonType: StringComparison.Ordinal)
                && string.Equals(a: Link, b: values.Link, comparisonType: StringComparison.Ordinal)
                && Start == values.Start
                && End == values.End
                && Equals(objA: Text, objB: values.Text))
        {
            return false;
        }

        Name = values.Name;
        Link = values.Link;
        Start = values.Start;
        End = values.End;
        Text = values.Text;
        RaiseVersion();
        return true;
    }

    [Obsolete(message: "For EF Core only.")]
    private Project()
    {
        Name = string.Empty;
    }
}
