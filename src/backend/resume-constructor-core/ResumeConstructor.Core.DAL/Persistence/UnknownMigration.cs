using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace ResumeConstructor.Core.DAL.Persistence;

/// <summary>
/// Finds the sign that a later build changed the database: a migration in its history that this build does not have.
/// This build may be unable to read what the later one stored, and a migration of its own does not fit that schema.
/// </summary>
internal static class UnknownMigration
{
    /// <summary>Finds the newest migration of a database that this build does not know.</summary>
    /// <param name="context">A context, which knows the migrations of this build.</param>
    /// <param name="applied">The migrations in the history of the database, in their order.</param>
    /// <returns>The name of the migration, or nothing when this build knows them all.</returns>
    internal static string? FindNewest(ResumeDbContext context, IEnumerable<string> applied)
    {
        return applied.Except(second: context.Database.GetMigrations(), comparer: StringComparer.OrdinalIgnoreCase)
                .LastOrDefault();
    }
}
