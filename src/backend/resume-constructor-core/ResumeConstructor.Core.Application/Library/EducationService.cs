using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Library;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>The use cases of the education entries of a library.</summary>
internal sealed class EducationService : IEducationService
{
    /// <summary>Initializes a new instance of the <see cref="EducationService"/> class.</summary>
    /// <param name="runner">The way to the store for a change whose values are checked.</param>
    public EducationService(LibraryChangeRunner runner)
    {
        _runner = runner;
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<EducationDto>> AddAsync(
            Guid accountId,
            Guid libraryId,
            EducationValuesDto values,
            CancellationToken cancellationToken)
    {
        return _runner.AddAsync<Education, EducationValues, EducationDto>(
                accountId: accountId,
                libraryId: libraryId,
                action: ChangeAction.EducationAdded,
                values: Check(values: values),
                answer: (_, education) => FlatItemMapping.EducationOf(education: education),
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<EducationDto>> EditAsync(
            Guid accountId,
            Guid educationId,
            int version,
            EducationValuesDto values,
            CancellationToken cancellationToken)
    {
        return _runner.EditAsync<Education, EducationValues, EducationDto>(
                accountId: accountId,
                id: educationId,
                version: version,
                action: ChangeAction.EducationEdited,
                values: Check(values: values),
                answer: (_, education) => FlatItemMapping.EducationOf(education: education),
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<EducationDto>> DeleteAsync(
            Guid accountId,
            Guid educationId,
            int version,
            CancellationToken cancellationToken)
    {
        return _runner.DeleteAsync<Education, EducationDto>(
                accountId: accountId,
                action: ChangeAction.EducationDeleted,
                id: educationId,
                version: version,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<EducationDto>> ReorderAsync(
            Guid accountId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken)
    {
        return _runner.ReorderAsync<Education, EducationDto>(
                accountId: accountId,
                action: ChangeAction.EducationReordered,
                parentId: null,
                ids: ids,
                cancellationToken: cancellationToken);
    }

    private readonly LibraryChangeRunner _runner;

    private static Checked<EducationValues> Check(EducationValuesDto values)
    {
        return EducationValues.Check(
                qualification: values.Qualification,
                institution: values.Institution,
                location: values.Location,
                start: values.Start,
                end: values.End,
                runs: TextRunMapping.RunsOf(runs: values.Runs));
    }
}
