using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Library;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>The use cases of the custom sections of a library.</summary>
internal sealed class CustomSectionService : ICustomSectionService
{
    /// <summary>Initializes a new instance of the <see cref="CustomSectionService"/> class.</summary>
    /// <param name="runner">The way to the store for a change whose values are checked.</param>
    public CustomSectionService(LibraryChangeRunner runner)
    {
        _runner = runner;
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<CustomSectionDto>> AddAsync(
            Guid accountId,
            Guid libraryId,
            string? title,
            CancellationToken cancellationToken)
    {
        return _runner.AddAsync<CustomSection, CustomSectionValues, CustomSectionDto>(
                accountId: accountId,
                libraryId: libraryId,
                action: ChangeAction.CustomSectionAdded,
                values: CustomSectionValues.Check(title: title),
                answer: GroupedItemMapping.CustomSectionOf,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<CustomSectionDto>> EditAsync(
            Guid accountId,
            Guid customSectionId,
            int version,
            string? title,
            CancellationToken cancellationToken)
    {
        return _runner.EditAsync<CustomSection, CustomSectionValues, CustomSectionDto>(
                accountId: accountId,
                id: customSectionId,
                version: version,
                action: ChangeAction.CustomSectionEdited,
                values: CustomSectionValues.Check(title: title),
                answer: GroupedItemMapping.CustomSectionOf,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<CustomSectionDto>> DeleteAsync(
            Guid accountId,
            Guid customSectionId,
            int version,
            CancellationToken cancellationToken)
    {
        return _runner.DeleteAsync<CustomSection, CustomSectionDto>(
                accountId: accountId,
                action: ChangeAction.CustomSectionDeleted,
                id: customSectionId,
                version: version,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<CustomSectionDto>> ReorderAsync(
            Guid accountId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken)
    {
        return _runner.ReorderAsync<CustomSection, CustomSectionDto>(
                accountId: accountId,
                action: ChangeAction.CustomSectionsReordered,
                parentId: null,
                ids: ids,
                cancellationToken: cancellationToken);
    }

    private readonly LibraryChangeRunner _runner;
}
