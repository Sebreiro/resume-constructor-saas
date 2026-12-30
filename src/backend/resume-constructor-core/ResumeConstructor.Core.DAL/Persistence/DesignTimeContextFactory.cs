using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ResumeConstructor.Core.DAL.Persistence;

/// <summary>
/// Makes the context for the <c>dotnet ef</c> commands, which run without the host. The commands that scaffold
/// and compare migrations read only the model, so the file this factory names is never opened by them.
/// </summary>
internal sealed class DesignTimeContextFactory : IDesignTimeDbContextFactory<ResumeDbContext>
{
    /// <inheritdoc />
    public ResumeDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<ResumeDbContext>();
        DatabaseProvider.Configure(builder: builder, file: new DatabaseFile(fullPath: DesignTimeFileName));
        return new ResumeDbContext(options: builder.Options);
    }

    private const string DesignTimeFileName = "design-time.db";
}
