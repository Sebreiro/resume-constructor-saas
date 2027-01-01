using System;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace ResumeConstructor.Core.DAL.Persistence;

/// <summary>Checks the owner of every row of user data that a context is about to save.</summary>
internal static class OwnerCheck
{
    /// <summary>Checks nothing yet.</summary>
    /// <param name="changes">The change tracker of the context, after the changes were detected.</param>
    /// <param name="ownerId">The id of the account the context was opened for, or nothing.</param>
    internal static void Run(ChangeTracker changes, Guid? ownerId)
    {
    }
}
