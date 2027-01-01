using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Library;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Text;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>The use cases of the bullets of a role.</summary>
internal sealed class BulletService : IBulletService
{
    /// <summary>Initializes a new instance of the <see cref="BulletService"/> class.</summary>
    /// <param name="runner">The way to the store for a change whose values are checked.</param>
    public BulletService(LibraryChangeRunner runner)
    {
        _runner = runner;
    }

    /// <inheritdoc />
    public async Task<LibraryResultDto<BulletDto>> AddAsync(
            Guid accountId,
            Guid roleId,
            IReadOnlyList<TextRunDto?>? runs,
            CancellationToken cancellationToken)
    {
        IReadOnlyList<RuleViolation> violations = Check(runs: runs, text: out FormattedText? text);
        if (text is null)
        {
            return Invalid(violations: violations);
        }

        ItemSeed seed = _runner.NewSeed();
        return await ChangeAsync(
                accountId: accountId,
                action: ChangeAction.BulletAdded,
                change: library => library.AddBullet(roleId: roleId, seed: seed, text: text),
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task<LibraryResultDto<BulletDto>> EditAsync(
            Guid accountId,
            Guid bulletId,
            int version,
            IReadOnlyList<TextRunDto?>? runs,
            CancellationToken cancellationToken)
    {
        IReadOnlyList<RuleViolation> violations = Check(runs: runs, text: out FormattedText? text);
        if (text is null)
        {
            return Invalid(violations: violations);
        }

        return await ChangeAsync(
                accountId: accountId,
                action: ChangeAction.BulletEdited,
                change: library => library.EditBullet(id: bulletId, version: version, text: text),
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<BulletDto>> DeleteAsync(
            Guid accountId,
            Guid bulletId,
            int version,
            CancellationToken cancellationToken)
    {
        return _runner.DeleteAsync<Bullet, BulletDto>(
                accountId: accountId,
                action: ChangeAction.BulletDeleted,
                id: bulletId,
                version: version,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<BulletDto>> ReorderAsync(
            Guid accountId,
            Guid roleId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken)
    {
        return _runner.ReorderAsync<Bullet, BulletDto>(
                accountId: accountId,
                action: ChangeAction.BulletsReordered,
                parentId: roleId,
                ids: ids,
                cancellationToken: cancellationToken);
    }

    private readonly LibraryChangeRunner _runner;

    /// <summary>
    /// Checks the text of a bullet. A request can name no list, and it can hold a run that is nothing. The domain
    /// knows neither, so the first is read as an empty text here and the second is refused.
    /// </summary>
    private static IReadOnlyList<RuleViolation> Check(IReadOnlyList<TextRunDto?>? runs, out FormattedText? text)
    {
        IReadOnlyList<TextRunDto?> typed = runs ?? [];
        TextRun[] known =
        [
            .. typed.OfType<TextRunDto>()
                    .Select(selector: run => new TextRun(text: run.Text, isBold: run.IsBold, link: run.Link)),
        ];
        if (known.Length < typed.Count)
        {
            text = null;
            return [new RuleViolation(field: LibraryField.BulletText, kind: RuleKind.Invalid, limit: null)];
        }

        Checked<FormattedText> bullet = BulletRules.Check(runs: known);
        text = bullet.Values;
        return bullet.Violations;
    }

    private static LibraryResultDto<BulletDto> Invalid(IReadOnlyList<RuleViolation> violations)
    {
        return LibraryChangeRunner.Invalid<BulletDto>(errors: LibraryFieldPaths.ErrorsOf(violations: violations));
    }

    private Task<LibraryResultDto<BulletDto>> ChangeAsync(
            Guid accountId,
            ChangeAction action,
            Func<UserLibrary, LibraryChangeResult> change,
            CancellationToken cancellationToken)
    {
        return _runner.ChangeItemAsync<Bullet, BulletDto>(
                accountId: accountId,
                action: action,
                change: change,
                answer: (_, bullet) => LibraryMapping.BulletOf(bullet: bullet),
                cancellationToken: cancellationToken);
    }
}
