using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ResumeConstructor.Core.DAL.Persistence;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>
/// Repeats the save of a change that another save beat. It is the one loop for every scope of the change log: a store
/// hands over one try, which opens a context of its own, reads the counter of the scope and then the rows, changes
/// them and saves once. A context whose save failed is never saved again, so each try starts on fresh rows. Every other
/// error of a save reaches the caller at once, because a second try would meet it again.
/// </summary>
internal static class BeatenSaves
{
    /// <summary>
    /// Makes a change, again from the start each time another save beat it. When a row that the save names is missing,
    /// the account was deleted during the call or the change is at fault: the first ends without an answer, and the
    /// error of the second is thrown.
    /// </summary>
    /// <typeparam name="TAnswer">What a try answers.</typeparam>
    /// <param name="makeTry">Makes one try in a context of its own, or answers nothing without an account.</param>
    /// <param name="isAccountStored">Tells whether the account is stored now, read in a context of its own.</param>
    /// <param name="logBeaten">Writes the log line of a beaten try that is made again, from its number.</param>
    /// <param name="cancellationToken">A token that cancels the call.</param>
    /// <returns>A task whose result is the answer of the last try, or nothing without an account.</returns>
    internal static async Task<TAnswer?> RepeatAsync<TAnswer>(
            Func<CancellationToken, Task<TAnswer?>> makeTry,
            Func<CancellationToken, Task<bool>> isAccountStored,
            Action<int> logBeaten,
            CancellationToken cancellationToken)
            where TAnswer : class
    {
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                return await makeTry(cancellationToken);
            }
            catch (DbUpdateException error) when (attempt < Tries && IsBeaten(error: error))
            {
                logBeaten(attempt);
            }
            catch (DbUpdateException error) when (DatabaseProvider.IsNamedRowMissing(error: error))
            {
                if (await isAccountStored(cancellationToken))
                {
                    throw;
                }

                return null;
            }
        }
    }

    /// <summary>
    /// How often a change is made before its error is thrown. Of saves at one moment at least one is stored, so each
    /// of five writers needs five tries at most.
    /// </summary>
    private const int Tries = 5;

    /// <summary>
    /// Tells whether a save failed because another save of the same scope was stored since this one read it. The
    /// counter has another revision then, or another save made the first counter. Both saves took the same number for
    /// their change, and EF Core writes the change before the counter, so the taken number is the usual sign.
    /// </summary>
    private static bool IsBeaten(DbUpdateException error)
    {
        return error is DbUpdateConcurrencyException
                || (DatabaseProvider.IsKeyTaken(error: error)
                        && error.Entries is [{ Entity: IChangeCounter or ChangeSet }]);
    }
}
