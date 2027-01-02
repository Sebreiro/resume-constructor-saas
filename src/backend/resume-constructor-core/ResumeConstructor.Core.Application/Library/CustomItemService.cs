using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Library;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>The use cases of the custom items of a custom section.</summary>
internal sealed class CustomItemService : ICustomItemService
{
    /// <summary>Initializes a new instance of the <see cref="CustomItemService"/> class.</summary>
    /// <param name="runner">The way to the store for a change whose values are checked.</param>
    public CustomItemService(LibraryChangeRunner runner)
    {
        _runner = runner;
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<CustomItemDto>> AddAsync(
            Guid accountId,
            Guid customSectionId,
            CustomItemValuesDto values,
            CancellationToken cancellationToken)
    {
        return _runner.AddUnderAsync<CustomItem, CustomSection, CustomItemValues, CustomItemDto>(
                accountId: accountId,
                parentId: customSectionId,
                action: ChangeAction.CustomItemAdded,
                values: Check(values: values),
                answer: (_, customItem) => GroupedItemMapping.CustomItemOf(customItem: customItem),
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<CustomItemDto>> EditAsync(
            Guid accountId,
            Guid customItemId,
            int version,
            CustomItemValuesDto values,
            CancellationToken cancellationToken)
    {
        return _runner.EditAsync<CustomItem, CustomItemValues, CustomItemDto>(
                accountId: accountId,
                id: customItemId,
                version: version,
                action: ChangeAction.CustomItemEdited,
                values: Check(values: values),
                answer: (_, customItem) => GroupedItemMapping.CustomItemOf(customItem: customItem),
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<CustomItemDto>> DeleteAsync(
            Guid accountId,
            Guid customItemId,
            int version,
            CancellationToken cancellationToken)
    {
        return _runner.DeleteAsync<CustomItem, CustomItemDto>(
                accountId: accountId,
                action: ChangeAction.CustomItemDeleted,
                id: customItemId,
                version: version,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<CustomItemDto>> ReorderAsync(
            Guid accountId,
            Guid customSectionId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken)
    {
        return _runner.ReorderAsync<CustomItem, CustomItemDto>(
                accountId: accountId,
                action: ChangeAction.CustomItemsReordered,
                parentId: customSectionId,
                ids: ids,
                cancellationToken: cancellationToken);
    }

    private readonly LibraryChangeRunner _runner;

    private static Checked<CustomItemValues> Check(CustomItemValuesDto values)
    {
        return CustomItemValues.Check(
                title: values.Title,
                subtitle: values.Subtitle,
                start: values.Start,
                end: values.End,
                runs: TextRunMapping.RunsOf(runs: values.Runs));
    }
}
