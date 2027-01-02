using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>
/// The use cases of the certifications of a library. The caller names the account that owns it in each call.
/// </summary>
public interface ICertificationService
{
    /// <summary>Adds a certification at the end of the certifications. Its id is made here.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="libraryId">
    /// The id of the library the form was opened for. Another one than the library of the account ends as
    /// <see cref="LibraryOutcome.NotFound"/>.
    /// </param>
    /// <param name="values">The values of the certification.</param>
    /// <param name="cancellationToken">A token that cancels the call before the certification is stored.</param>
    /// <returns>A task whose result is the stored certification, or why it was not added.</returns>
    Task<LibraryResultDto<CertificationDto>> AddAsync(
            Guid accountId,
            Guid libraryId,
            CertificationValuesDto values,
            CancellationToken cancellationToken);

    /// <summary>
    /// Gives a certification other values. The values it already has are a success that stores nothing.
    /// </summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="certificationId">The id of the certification.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="values">The values, all of them.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result is the stored certification, or why it was not changed.</returns>
    Task<LibraryResultDto<CertificationDto>> EditAsync(
            Guid accountId,
            Guid certificationId,
            int version,
            CertificationValuesDto values,
            CancellationToken cancellationToken);

    /// <summary>Deletes a certification.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="certificationId">The id of the certification.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the certification is deleted, or why it is not.</returns>
    Task<LibraryResultDto<CertificationDto>> DeleteAsync(
            Guid accountId,
            Guid certificationId,
            int version,
            CancellationToken cancellationToken);

    /// <summary>Puts the certifications into another order.</summary>
    /// <param name="accountId">The id of the account that owns the library.</param>
    /// <param name="ids">The ids of all certifications in the new order, each once.</param>
    /// <param name="cancellationToken">A token that cancels the call before the change is stored.</param>
    /// <returns>A task whose result holds no item: that the order is stored, or why it is not.</returns>
    Task<LibraryResultDto<CertificationDto>> ReorderAsync(
            Guid accountId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken);
}
