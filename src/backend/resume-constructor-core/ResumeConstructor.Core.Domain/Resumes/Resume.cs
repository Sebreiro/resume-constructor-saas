using System;
using System.Diagnostics.CodeAnalysis;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Ownership;

namespace ResumeConstructor.Core.Domain.Resumes;

/// <summary>
/// A resume itself: its name and its times. What it says about the library stands in rows of their own, a
/// <see cref="ResumeItem"/> or a <see cref="ResumeSection"/> each. Only <see cref="UserResume"/> makes and changes it.
/// The id and the owner never change, and a resume that is deleted is marked and stays stored.
/// </summary>
[SuppressMessage(
        category: "Naming",
        checkId: "CA1716:Identifiers should not match keywords",
        Justification = "A resume is what the product is about, and no consumer is written in Visual Basic.")]
public sealed class Resume : IOwnedEntity
{
    /// <inheritdoc/>
    public Guid AccountId { get; private set; }

    /// <summary>Gets the id of the resume. It is never given to another one.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the name of the resume, which the user gives it. It need not be unique.</summary>
    public string Name { get; private set; }

    /// <summary>
    /// Gets the version of the resume, from <see cref="LibraryItem.FirstVersion"/> on. It is raised by one when the
    /// name changes, and neither by a tick, nor by an order, nor by the deletion.
    /// </summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the resume was made.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the moment the resume was deleted, or nothing for one that exists.</summary>
    public DateTimeOffset? DeletedAt { get; private set; }

    /// <summary>Initializes a new instance of the <see cref="Resume"/> class.</summary>
    /// <param name="seed">The id and the time of creation.</param>
    /// <param name="accountId">The id of the account that owns the resume.</param>
    /// <param name="values">The checked name.</param>
    internal Resume(ItemSeed seed, Guid accountId, ResumeNameValues values)
    {
        AccountId = accountId;
        Id = seed.Id;
        Name = values.Name;
        Version = LibraryItem.FirstVersion;
        CreatedAt = seed.CreatedAt;
    }

    /// <summary>Gives the resume another name and raises its version. The name it has changes nothing.</summary>
    /// <param name="values">The checked name.</param>
    /// <returns>True when the name changed.</returns>
    internal bool Rename(ResumeNameValues values)
    {
        if (string.Equals(a: Name, b: values.Name, comparisonType: StringComparison.Ordinal))
        {
            return false;
        }

        Name = values.Name;
        Version++;
        return true;
    }

    /// <summary>Marks the resume as deleted. Its version stays.</summary>
    /// <param name="deletedAt">The moment of the deletion.</param>
    internal void MarkDeleted(DateTimeOffset deletedAt)
    {
        DeletedAt = deletedAt;
    }

    [Obsolete(message: "For EF Core only.")]
    private Resume()
    {
        Name = string.Empty;
    }
}
