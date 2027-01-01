using System;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// An interceptor of the context of a test host. It changes nothing; it only runs what the <see cref="WriteSeam"/>
/// of the test holds, just before a transaction starts.
/// </summary>
internal sealed class HeldTransactionInterceptor : DbTransactionInterceptor
{
    /// <summary>Initializes a new instance of the <see cref="HeldTransactionInterceptor"/> class.</summary>
    /// <param name="seam">The seam of the test.</param>
    public HeldTransactionInterceptor(WriteSeam seam)
    {
        _seam = seam;
    }

    /// <inheritdoc />
    public override async ValueTask<InterceptionResult<DbTransaction>> TransactionStartingAsync(
            DbConnection connection,
            TransactionStartingEventData eventData,
            InterceptionResult<DbTransaction> result,
            CancellationToken cancellationToken = default)
    {
        Func<Task>? beforeWrite = _seam.BeforeWrite;
        if (beforeWrite is not null)
        {
            await beforeWrite();
        }

        return result;
    }

    private readonly WriteSeam _seam;
}
