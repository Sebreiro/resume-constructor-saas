using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.ChangeLog;
using ResumeConstructor.Core.DAL.Library;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.DAL.Resumes;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Ownership;
using ResumeConstructor.Core.Domain.Resumes;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// Every stored row of user data of one account as text, so a test can prove that a call changed none of them.
/// </summary>
internal static class StoredLibraryRows
{
    /// <summary>
    /// Reads the rows of an account from every table that has an owner, with every column: the counter of the library
    /// with its revision, the profile, the items, also the deleted ones, the resumes, also the deleted ones, with
    /// their rows and counters, and the changes with their entries. It fails when the model has an owned table that it
    /// does not read.
    /// </summary>
    /// <param name="factory">The host under test: the factory itself, or a host derived from it.</param>
    /// <param name="accountId">The id of the account.</param>
    /// <returns>A task whose result is one line for each row, which begins with the name of its table.</returns>
    internal static async Task<IReadOnlyList<string>> ReadAsync(
            WebApplicationFactory<Program> factory,
            Guid accountId)
    {
        await using ResumeDbContext context = await factory.Services.GetRequiredService<OwnedContexts>().OpenAsync(
                accountId: accountId,
                cancellationToken: TestContext.Current.CancellationToken);
        OwnedTablesOf(context: context).ShouldBe(expected: _tables, ignoreOrder: true);
        return
        [
            .. await LinesOfAsync<LibraryCounter>(context: context, accountId: accountId),
            .. await LinesOfAsync<Profile>(context: context, accountId: accountId),
            .. await LinesOfAsync<LibraryItem>(context: context, accountId: accountId),
            .. await LinesOfAsync<Resume>(context: context, accountId: accountId),
            .. await LinesOfAsync<ResumeItem>(context: context, accountId: accountId),
            .. await LinesOfAsync<ResumeSection>(context: context, accountId: accountId),
            .. await LinesOfAsync<ResumeRevision>(context: context, accountId: accountId),
            .. await LinesOfAsync<ChangeSet>(context: context, accountId: accountId),
            .. await LinesOfAsync<ChangeEntry>(context: context, accountId: accountId),
        ];
    }

    /// <summary>Counts the rows of one table in what <see cref="ReadAsync"/> gave.</summary>
    /// <param name="rows">The rows.</param>
    /// <param name="table">The name of the table.</param>
    /// <returns>The number of rows.</returns>
    internal static int CountOf(IReadOnlyList<string> rows, string table)
    {
        return rows.Count(predicate: row => row.StartsWith(
                value: $"{table}:",
                comparisonType: StringComparison.Ordinal));
    }

    private static readonly string[] _tables =
    [
        "library",
        "profile",
        "library_item",
        "resume",
        "resume_item",
        "resume_section",
        "resume_revision",
        "change_set",
        "change_entry",
    ];

    private static IEnumerable<string?> OwnedTablesOf(ResumeDbContext context)
    {
        return context.Model.GetEntityTypes()
                .Where(predicate: entity => typeof(IOwnedEntity).IsAssignableFrom(c: entity.ClrType))
                .Select(selector: entity => entity.GetTableName())
                .Distinct(comparer: StringComparer.Ordinal);
    }

    private static async Task<string[]> LinesOfAsync<TEntity>(ResumeDbContext context, Guid accountId)
            where TEntity : class, IOwnedEntity
    {
        TEntity[] rows = await context.Set<TEntity>()
                .IgnoreQueryFilters()
                .Where(predicate: row => row.AccountId == accountId)
                .ToArrayAsync(cancellationToken: TestContext.Current.CancellationToken);
        return
        [
            .. rows.Select(selector: row => LineOf(context: context, row: row))
                    .Order(comparer: StringComparer.Ordinal),
        ];
    }

    private static string LineOf(ResumeDbContext context, object row)
    {
        IEnumerable<string> columns = context.Entry(entity: row).Properties
                .Select(selector: property => TextOf(property: property.Metadata, value: property.CurrentValue));
        return $"{context.Entry(entity: row).Metadata.GetTableName()}: {string.Join(separator: "; ", values: columns)}";
    }

    private static string TextOf(IProperty property, object? value)
    {
        object? stored = value is null
                ? null
                : property.GetTypeMapping().Converter?.ConvertToProvider(arg: value) ?? value;
        return string.Create(provider: CultureInfo.InvariantCulture, handler: $"{property.GetColumnName()}={stored}");
    }
}
