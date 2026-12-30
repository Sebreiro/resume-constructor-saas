using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.DAL.Abstractions.Persistence;

/// <summary>Reads whether the database can be used.</summary>
public interface IDatabaseStatusReader
{
    /// <summary>
    /// Asks the database whether it opens and whether every migration of the service is applied in it. A database
    /// that cannot be opened or read is an answer, not an error.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the read.</param>
    /// <returns>
    /// A task whose result is true when the database opens and no migration is pending, and false otherwise.
    /// </returns>
    Task<bool> IsReadyAsync(CancellationToken cancellationToken);
}
