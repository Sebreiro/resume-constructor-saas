using System;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>The use cases of a library as a whole. The caller names the account that owns it in each call.</summary>
public interface ILibraryService
{
    /// <summary>Reads the whole library of an account. An account that saved nothing yet has an empty one.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="cancellationToken">A token that cancels the call.</param>
    /// <returns>
    /// A task whose result is <see cref="LibraryOutcome.Done"/> with the library, or
    /// <see cref="LibraryOutcome.AccountGone"/>.
    /// </returns>
    Task<LibraryResultDto<LibraryDto>> ReadAsync(Guid accountId, CancellationToken cancellationToken);
}
