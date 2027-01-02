using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.Domain.Ownership;

namespace ResumeConstructor.Core.IntegrationTests.Persistence;

/// <summary>
/// The check that walks the model of a context and finds every table of user data that is not kept apart by account.
/// </summary>
internal static class OwnedModelCheck
{
    /// <summary>
    /// Gets the tables that belong to no single signed-in user, each with its reason. A table of user data never
    /// joins them.
    /// </summary>
    internal static IReadOnlyDictionary<string, string> Exceptions { get; } = new Dictionary<string, string>(
            comparer: StringComparer.Ordinal)
    {
        ["account"] = "It is the owner itself, and a sign-in reads it before a user is known.",
        ["account_consent"] = "It proves what a person accepted at the sign-up, when nobody is signed in yet.",
        ["account_mail_stamp"] = "It limits the e-mails to an address, also for a person who is not signed in.",
        ["account_login"] = "A sign-in with an identity provider finds the account by it, before a user is known.",
        ["outbox_message"] = "The mail worker takes the due rows of every account, and they hold no user data.",
        ["data_protection_key"] = "The keys protect the cookies and links of the whole host and belong to nobody.",
    };

    /// <summary>
    /// Gets the owned tables that the change log does not record, each with its reason. What a user enters never joins
    /// them.
    /// </summary>
    internal static IReadOnlyDictionary<string, string> NotRecorded { get; } = new Dictionary<string, string>(
            comparer: StringComparer.Ordinal)
    {
        ["library"] = "It only counts the changes, and each change holds its number already.",
        ["resume_revision"] = "It only counts, and the log would otherwise record the counter at every tick.",
        ["change_set"] = "It is the log itself, and a record of the log would need a record of its own.",
        ["change_entry"] = "It is the log itself, and a record of the log would need a record of its own.",
    };

    /// <summary>
    /// Finds every mistake in the tables of a model. An entity that does not implement <see cref="IOwnedEntity"/> has
    /// to be stored in a table of <see cref="Exceptions"/>, so a new table of user data is found until it is owned. An
    /// owned table has the owner column, which is never empty, a foreign key to the account that deletes its rows, a
    /// primary key and foreign keys that start with the owner and delete nothing by themselves, and the filter on the
    /// owner.
    /// </summary>
    /// <param name="model">The model of a context.</param>
    /// <returns>One line per mistake, which starts with the name of the table; none for a model without one.</returns>
    internal static IReadOnlyList<string> Find(IModel model)
    {
        return [.. model.GetEntityTypes().SelectMany(selector: FindInEntity)];
    }

    private const string AccountTable = "account";
    private const string OwnerColumn = "account_id";

    private static IEnumerable<string> FindInEntity(IEntityType entity)
    {
        string table = TableOf(entity: entity);
        return MistakesOf(entity: entity, table: table).Select(selector: mistake => $"{table}: {mistake}");
    }

    private static IEnumerable<string> MistakesOf(IEntityType entity, string table)
    {
        if (!typeof(IOwnedEntity).IsAssignableFrom(c: entity.ClrType))
        {
            return Exceptions.ContainsKey(key: table) ? [] : ["has no owner and is not on the list of exceptions"];
        }

        if (entity.BaseType is not null)
        {
            return
            [
                .. MistakesOfADerivedEntity(entity: entity, table: table),
                .. entity.GetDeclaredForeignKeys().SelectMany(selector: MistakesOfAKey),
            ];
        }

        if (!HasOwnerColumn(entity: entity))
        {
            return [$"has no column {OwnerColumn} that is never empty"];
        }

        return
        [
            .. MistakesOfARoot(entity: entity),
            .. entity.GetDeclaredForeignKeys().SelectMany(selector: MistakesOfAKey),
        ];
    }

    private static IEnumerable<string> MistakesOfADerivedEntity(IEntityType entity, string table)
    {
        if (!string.Equals(
                a: table,
                b: TableOf(entity: entity.GetRootType()),
                comparisonType: StringComparison.Ordinal))
        {
            yield return "is a second table of one entity, and the filter is only on the first";
        }
    }

    private static IEnumerable<string> MistakesOfARoot(IEntityType entity)
    {
        if (entity.FindPrimaryKey() is not IKey key || !StartsWithOwner(properties: key.Properties))
        {
            yield return "has a primary key that does not start with the owner";
        }

        if (!entity.GetDeclaredForeignKeys().Any(predicate: IsKeyToTheOwner))
        {
            yield return $"has no foreign key to {AccountTable} that deletes its rows";
        }

        if (entity.FindDeclaredQueryFilter(filterKey: OwnerFilter.Name) is null)
        {
            yield return $"has no filter {OwnerFilter.Name}";
        }
    }

    private static IEnumerable<string> MistakesOfAKey(IForeignKey key)
    {
        if (IsKeyToTheOwner(key: key))
        {
            yield break;
        }

        string parent = TableOf(entity: key.PrincipalEntityType);
        if (!StartsWithOwner(properties: key.Properties) || !StartsWithOwner(properties: key.PrincipalKey.Properties))
        {
            yield return $"has a foreign key to {parent} that does not start with the owner";
        }

        if (key.DeleteBehavior is not DeleteBehavior.NoAction)
        {
            yield return $"has a delete rule on the foreign key to {parent}";
        }
    }

    private static bool HasOwnerColumn(IEntityType entity)
    {
        return entity.FindProperty(name: nameof(IOwnedEntity.AccountId)) is IProperty { IsNullable: false } owner
                && string.Equals(
                        a: owner.GetColumnName(),
                        b: OwnerColumn,
                        comparisonType: StringComparison.Ordinal);
    }

    private static bool IsKeyToTheOwner(IForeignKey key)
    {
        return key.Properties.Count == 1
                && StartsWithOwner(properties: key.Properties)
                && string.Equals(
                        a: TableOf(entity: key.PrincipalEntityType),
                        b: AccountTable,
                        comparisonType: StringComparison.Ordinal)
                && key.DeleteBehavior is DeleteBehavior.Cascade;
    }

    private static bool StartsWithOwner(IReadOnlyList<IProperty> properties)
    {
        return string.Equals(
                a: properties[0].Name,
                b: nameof(IOwnedEntity.AccountId),
                comparisonType: StringComparison.Ordinal);
    }

    private static string TableOf(IEntityType entity)
    {
        return entity.GetTableName() ?? entity.DisplayName();
    }
}
