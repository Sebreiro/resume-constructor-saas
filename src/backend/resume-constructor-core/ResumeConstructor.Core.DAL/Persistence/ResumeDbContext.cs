using Microsoft.EntityFrameworkCore;

namespace ResumeConstructor.Core.DAL.Persistence;

/// <summary>
/// The EF Core context of the service. It has no entity yet: the first feature that stores data adds one, with a
/// migration.
/// </summary>
internal sealed class ResumeDbContext : DbContext
{
    /// <summary>Initializes a new instance of the <see cref="ResumeDbContext"/> class.</summary>
    /// <param name="options">The options of the context, which name the database to open.</param>
    public ResumeDbContext(DbContextOptions<ResumeDbContext> options)
            : base(options: options)
    {
    }
}
