using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Persistence;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// What a test does at the moment a context of its host starts a transaction, which is where a store of the data
/// access layer starts its write. With nothing set, a transaction starts at once.
/// </summary>
internal sealed class WriteSeam
{
    /// <summary>Gets or sets what runs before a transaction starts, or nothing.</summary>
    internal Func<Task>? BeforeWrite
    {
        get { return Volatile.Read(location: ref _beforeWrite); }
        set { Volatile.Write(location: ref _beforeWrite, value: value); }
    }

    /// <summary>Puts the seam before the transactions of every context of a test host.</summary>
    /// <param name="services">The test services of the host.</param>
    internal void AddTo(IServiceCollection services)
    {
        services.ConfigureDbContext<ResumeDbContext>(
                optionsAction: options => options.AddInterceptors(new HeldTransactionInterceptor(seam: this)),
                optionsLifetime: ServiceLifetime.Singleton);
    }

    private Func<Task>? _beforeWrite;
}
