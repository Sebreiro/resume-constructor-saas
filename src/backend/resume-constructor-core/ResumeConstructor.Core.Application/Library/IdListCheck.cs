using System.Collections.Generic;
using System.Linq;
using ResumeConstructor.Core.Application.Abstractions.Account;
using ResumeConstructor.Core.Application.Abstractions.Library;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>
/// The check of a list whose entries each name one thing by an id, such as an order or a tick. Each request has a
/// bound and a path of its own, so the caller gives both.
/// </summary>
internal static class IdListCheck
{
    /// <summary>
    /// Checks a list: it has at least one entry, no entry twice and not more entries than the bound. The bound comes
    /// first, so the entries of a list that is too long are not looked at.
    /// </summary>
    /// <typeparam name="T">The type of an entry. Two equal entries name the same thing.</typeparam>
    /// <param name="ids">The entries.</param>
    /// <param name="limit">The greatest number of entries.</param>
    /// <param name="path">The path of the list in the request.</param>
    /// <returns>The broken rule, or nothing when the list is accepted.</returns>
    internal static LibraryFieldErrorDto? Check<T>(IReadOnlyList<T> ids, int limit, string path)
    {
        if (ids.Count > limit)
        {
            return new LibraryFieldErrorDto(path: path, kind: FieldErrorKind.TooLong, limit: limit);
        }

        bool isAccepted = ids.Count > 0 && ids.Distinct().Count() == ids.Count;
        return isAccepted ? null : InvalidAt(path: path);
    }

    /// <summary>Gives the error of a list with an entry that names nothing, or that is named twice.</summary>
    /// <param name="path">The path of the list in the request.</param>
    /// <returns>The error, which has no limit.</returns>
    internal static LibraryFieldErrorDto InvalidAt(string path)
    {
        return new LibraryFieldErrorDto(path: path, kind: FieldErrorKind.Invalid, limit: null);
    }
}
