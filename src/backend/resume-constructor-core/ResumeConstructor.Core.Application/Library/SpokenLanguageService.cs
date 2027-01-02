using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Library;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>The use cases of the spoken languages of a library.</summary>
internal sealed class SpokenLanguageService : ISpokenLanguageService
{
    /// <summary>Initializes a new instance of the <see cref="SpokenLanguageService"/> class.</summary>
    /// <param name="runner">The way to the store for a change whose values are checked.</param>
    public SpokenLanguageService(LibraryChangeRunner runner)
    {
        _runner = runner;
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<SpokenLanguageDto>> AddAsync(
            Guid accountId,
            Guid libraryId,
            SpokenLanguageValuesDto values,
            CancellationToken cancellationToken)
    {
        return _runner.AddAsync<SpokenLanguage, SpokenLanguageValues, SpokenLanguageDto>(
                accountId: accountId,
                libraryId: libraryId,
                action: ChangeAction.SpokenLanguageAdded,
                values: Check(values: values),
                answer: (_, spokenLanguage) => FlatItemMapping.SpokenLanguageOf(spokenLanguage: spokenLanguage),
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<SpokenLanguageDto>> EditAsync(
            Guid accountId,
            Guid spokenLanguageId,
            int version,
            SpokenLanguageValuesDto values,
            CancellationToken cancellationToken)
    {
        return _runner.EditAsync<SpokenLanguage, SpokenLanguageValues, SpokenLanguageDto>(
                accountId: accountId,
                id: spokenLanguageId,
                version: version,
                action: ChangeAction.SpokenLanguageEdited,
                values: Check(values: values),
                answer: (_, spokenLanguage) => FlatItemMapping.SpokenLanguageOf(spokenLanguage: spokenLanguage),
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<SpokenLanguageDto>> DeleteAsync(
            Guid accountId,
            Guid spokenLanguageId,
            int version,
            CancellationToken cancellationToken)
    {
        return _runner.DeleteAsync<SpokenLanguage, SpokenLanguageDto>(
                accountId: accountId,
                action: ChangeAction.SpokenLanguageDeleted,
                id: spokenLanguageId,
                version: version,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<SpokenLanguageDto>> ReorderAsync(
            Guid accountId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken)
    {
        return _runner.ReorderAsync<SpokenLanguage, SpokenLanguageDto>(
                accountId: accountId,
                action: ChangeAction.SpokenLanguagesReordered,
                parentId: null,
                ids: ids,
                cancellationToken: cancellationToken);
    }

    private readonly LibraryChangeRunner _runner;

    private static Checked<SpokenLanguageValues> Check(SpokenLanguageValuesDto values)
    {
        return SpokenLanguageValues.Check(
                name: values.Name,
                level: LanguageLevelMapping.StoredLevelOf(level: values.Level));
    }
}
