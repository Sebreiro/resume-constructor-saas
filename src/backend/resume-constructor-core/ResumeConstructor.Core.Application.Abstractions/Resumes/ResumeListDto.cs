using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.Application.Abstractions.Resumes;

/// <summary>The resumes of one account, without the ones that are deleted.</summary>
public sealed class ResumeListDto
{
    /// <summary>Initializes a new instance of the <see cref="ResumeListDto"/> class.</summary>
    /// <param name="libraryId">The id of the library the resumes are made from.</param>
    /// <param name="resumes">The resumes, the newest first.</param>
    public ResumeListDto(Guid libraryId, IReadOnlyList<ResumeListItemDto> resumes)
    {
        LibraryId = libraryId;
        Resumes = resumes;
    }

    /// <summary>
    /// Gets the id of the library the resumes are made from, which is the id of its account. A new resume names the
    /// library by it, so a form that was opened under one account never makes a resume of another one.
    /// </summary>
    public Guid LibraryId { get; private set; }

    /// <summary>Gets the resumes, the newest first; an empty list when there is none.</summary>
    public IReadOnlyList<ResumeListItemDto> Resumes { get; private set; }
}
