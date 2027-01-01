using System;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Persistence;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// An interceptor of the contexts of a test host that lets the first inserts into one table fail, as a full disk would,
/// and every later one pass. So a test sees what a store does with a failure that goes away, or that stays.
/// </summary>
internal sealed class FailingInsertInterceptor : DbCommandInterceptor
{
    /// <inheritdoc />
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
    {
        if (command.CommandText.Contains(value: _insert, comparisonType: StringComparison.Ordinal)
                && Interlocked.Decrement(location: ref _failuresLeft) >= 0)
        {
            throw new InvalidOperationException(message: "The test lets the insert fail.");
        }

        return ValueTask.FromResult(result: result);
    }

    /// <summary>Initializes a new instance of the <see cref="FailingInsertInterceptor"/> class.</summary>
    /// <param name="table">The name of the table.</param>
    /// <param name="failures">How many inserts fail.</param>
    internal FailingInsertInterceptor(string table, int failures)
    {
        _insert = $"INSERT INTO \"{table}\"";
        _failuresLeft = failures;
    }

    /// <summary>Puts the interceptor into every context of a test host.</summary>
    /// <param name="services">The test services of the host.</param>
    internal void AddTo(IServiceCollection services)
    {
        services.ConfigureDbContext<ResumeDbContext>(
                optionsAction: options => options.AddInterceptors(this),
                optionsLifetime: ServiceLifetime.Singleton);
    }

    private readonly string _insert;
    private int _failuresLeft;
}
