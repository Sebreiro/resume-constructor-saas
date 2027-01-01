using System;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Persistence;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// An interceptor of the contexts of a test host that lets the write of an entry of the change log fail, as a full
/// disk would in the middle of a save. The commands before it in the same save were run already, so a test sees
/// whether they are taken back. Until a test sets <see cref="IsFailing"/>, it changes nothing.
/// </summary>
internal sealed class FailingLogInterceptor : DbCommandInterceptor
{
    /// <inheritdoc />
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
    {
        if (IsFailing && command.CommandText.Contains(value: EntryInsert, comparisonType: StringComparison.Ordinal))
        {
            Failures++;
            throw new InvalidOperationException(message: "The test lets the write of the change log fail.");
        }

        return ValueTask.FromResult(result: result);
    }

    /// <summary>Gets or sets a value indicating whether the write of an entry fails.</summary>
    internal bool IsFailing { get; set; }

    /// <summary>Gets how many writes of an entry failed.</summary>
    internal int Failures { get; private set; }

    /// <summary>Puts the interceptor into every context of a test host.</summary>
    /// <param name="services">The test services of the host.</param>
    internal void AddTo(IServiceCollection services)
    {
        services.ConfigureDbContext<ResumeDbContext>(
                optionsAction: options => options.AddInterceptors(this),
                optionsLifetime: ServiceLifetime.Singleton);
    }

    private const string EntryInsert = "INSERT INTO \"change_entry\"";
}
