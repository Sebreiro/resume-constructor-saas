using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Resumes;

/// <summary>
/// The body of <c>GET /api/resumes</c>: the resumes of the signed-in account, without what is deleted.
/// </summary>
public sealed class ResumesResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="ResumesResponseDto"/> class.</summary>
    /// <param name="libraryId">The id of the library the resumes are made from.</param>
    /// <param name="resumes">The resumes, the newest first. The list may be empty.</param>
    public ResumesResponseDto(Guid libraryId, IReadOnlyList<ResumeListItemResponseDto> resumes)
    {
        LibraryId = libraryId;
        Resumes = resumes;
    }

    /// <summary>
    /// Gets the id of the library the resumes are made from, the one that <c>GET /api/library</c> names too. The
    /// request for a new resume sends it back, so a form that was opened for one account can never make a resume for
    /// another one.
    /// </summary>
    public Guid LibraryId { get; private set; }

    /// <summary>Gets the resumes, the newest first. The list may be empty and is never missing.</summary>
    public IReadOnlyList<ResumeListItemResponseDto> Resumes { get; private set; }
}
