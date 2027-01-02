using System;
using System.Linq;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using ResumeConstructor.Core.Domain.Ownership;

namespace ResumeConstructor.Core.DAL.Persistence;

/// <summary>
/// Gives every entity with user data the query filter <c>owner</c>, so a query reads only the rows of the account
/// that its context was opened for. The filter is set here and in no mapping class, so none can forget it.
/// </summary>
internal static class OwnerFilter
{
    /// <summary>The name of the filter. No mapping class uses it.</summary>
    internal const string Name = "owner";

    /// <summary>
    /// Sets the filter on every root entity that implements <see cref="IOwnedEntity"/>; the classes derived from a
    /// root share its filter. It runs after the mapping classes. The filter compares the owner of a row with
    /// <see cref="ResumeDbContext.OwnerId"/> of the context that runs the query: EF Core puts that context in the
    /// place of the one given here, so the model, which every context shares, holds no id of an account.
    /// </summary>
    /// <param name="modelBuilder">The builder of the model, with every entity mapped.</param>
    /// <param name="context">The context that builds the model.</param>
    internal static void Apply(ModelBuilder modelBuilder, ResumeDbContext context)
    {
        IMutableEntityType[] roots =
        [
            .. modelBuilder.Model.GetEntityTypes().Where(predicate: type =>
                    type.BaseType is null && typeof(IOwnedEntity).IsAssignableFrom(c: type.ClrType)),
        ];
        foreach (IMutableEntityType root in roots)
        {
            root.SetQueryFilter(filterKey: Name, filter: IsOwnRow(rowType: root.ClrType, context: context));
        }
    }

    private static LambdaExpression IsOwnRow(Type rowType, ResumeDbContext context)
    {
        ParameterExpression row = Expression.Parameter(type: rowType, name: "row");
        MemberExpression rowOwner = Expression.Property(
                expression: row,
                propertyName: nameof(IOwnedEntity.AccountId));
        MemberExpression contextOwner = Expression.Property(
                expression: Expression.Constant(value: context),
                propertyName: nameof(ResumeDbContext.OwnerId));
        BinaryExpression isOwn = Expression.Equal(
                left: Expression.Convert(expression: rowOwner, type: typeof(Guid?)),
                right: contextOwner);
        return Expression.Lambda(body: isOwn, parameters: row);
    }
}
