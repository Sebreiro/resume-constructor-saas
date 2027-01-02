using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Library;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>The use cases of the certifications of a library.</summary>
internal sealed class CertificationService : ICertificationService
{
    /// <summary>Initializes a new instance of the <see cref="CertificationService"/> class.</summary>
    /// <param name="runner">The way to the store for a change whose values are checked.</param>
    public CertificationService(LibraryChangeRunner runner)
    {
        _runner = runner;
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<CertificationDto>> AddAsync(
            Guid accountId,
            Guid libraryId,
            CertificationValuesDto values,
            CancellationToken cancellationToken)
    {
        return _runner.AddAsync<Certification, CertificationValues, CertificationDto>(
                accountId: accountId,
                libraryId: libraryId,
                action: ChangeAction.CertificationAdded,
                values: Check(values: values),
                answer: (_, certification) => FlatItemMapping.CertificationOf(certification: certification),
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<CertificationDto>> EditAsync(
            Guid accountId,
            Guid certificationId,
            int version,
            CertificationValuesDto values,
            CancellationToken cancellationToken)
    {
        return _runner.EditAsync<Certification, CertificationValues, CertificationDto>(
                accountId: accountId,
                id: certificationId,
                version: version,
                action: ChangeAction.CertificationEdited,
                values: Check(values: values),
                answer: (_, certification) => FlatItemMapping.CertificationOf(certification: certification),
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<CertificationDto>> DeleteAsync(
            Guid accountId,
            Guid certificationId,
            int version,
            CancellationToken cancellationToken)
    {
        return _runner.DeleteAsync<Certification, CertificationDto>(
                accountId: accountId,
                action: ChangeAction.CertificationDeleted,
                id: certificationId,
                version: version,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<CertificationDto>> ReorderAsync(
            Guid accountId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken)
    {
        return _runner.ReorderAsync<Certification, CertificationDto>(
                accountId: accountId,
                action: ChangeAction.CertificationsReordered,
                parentId: null,
                ids: ids,
                cancellationToken: cancellationToken);
    }

    private readonly LibraryChangeRunner _runner;

    private static Checked<CertificationValues> Check(CertificationValuesDto values)
    {
        return CertificationValues.Check(
                name: values.Name,
                issuer: values.Issuer,
                issued: values.Issued,
                expires: values.Expires,
                link: values.Link);
    }
}
