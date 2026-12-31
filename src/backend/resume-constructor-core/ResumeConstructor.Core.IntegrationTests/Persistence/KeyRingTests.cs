using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Persistence;

/// <summary>
/// Proofs of the key ring of ASP.NET Core Data Protection, whose keys protect the session cookie and the link
/// tokens: the keys are stored in the database of the host, so a second host on the same database reads what
/// the first protected, as a host does after a restart, and a host on another database cannot read it.
/// </summary>
public sealed class KeyRingTests
{
    /// <summary>
    /// After a host has protected a text for the first time, the table <c>data_protection_key</c> of its
    /// database holds one key.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Protect_FirstUse_StoresOneKeyInTheDatabase()
    {
        await using var factory = new ResumeApiFactory();

        string protectedText = ProtectorOf(factory: factory).Protect(plaintext: Text);
        int keys = await CountKeysAsync(factory: factory);

        protectedText.ShouldNotContain(expected: Text, caseSensitivity: Case.Sensitive);
        keys.ShouldBe(expected: 1);
    }

    /// <summary>
    /// Two hosts are built on one database file. The second host reads the text that the first protected, and it
    /// makes no key of its own: the table still holds the one key.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Unprotect_SecondHostOnTheSameDatabase_ReadsWhatTheFirstProtected()
    {
        using var folder = new TempFolder();
        string databasePath = Path.Combine(path1: folder.FullPath, path2: "resume-constructor.db");
        await using var first = new ResumeApiFactory(databasePath: databasePath);
        string protectedText = ProtectorOf(factory: first).Protect(plaintext: Text);
        await using var second = new ResumeApiFactory(databasePath: databasePath);

        string text = ProtectorOf(factory: second).Unprotect(protectedData: protectedText);
        int keys = await CountKeysAsync(factory: second);

        text.ShouldBe(expected: Text);
        keys.ShouldBe(expected: 1);
    }

    /// <summary>
    /// A host with a database of its own has keys of its own: it cannot read a text that another host protected.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Unprotect_HostOnAnotherDatabase_Fails()
    {
        await using var first = new ResumeApiFactory();
        await using var other = new ResumeApiFactory();
        string protectedText = ProtectorOf(factory: first).Protect(plaintext: Text);
        IDataProtector protector = ProtectorOf(factory: other);

        Should.Throw<CryptographicException>(actual: () => protector.Unprotect(protectedData: protectedText));
    }

    private const string Purpose = "ResumeConstructor.Core.IntegrationTests.KeyRing";
    private const string Text = "a text that only the keys of its own database open";

    private static IDataProtector ProtectorOf(ResumeApiFactory factory)
    {
        return factory.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector(purpose: Purpose);
    }

    private static async Task<int> CountKeysAsync(ResumeApiFactory factory)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        return await context.DataProtectionKeys.CountAsync(
                cancellationToken: TestContext.Current.CancellationToken);
    }

    private sealed class TempFolder : IDisposable
    {
        public void Dispose()
        {
            ResumeApiFactory.ClearConnectionPools();
            Directory.Delete(path: FullPath, recursive: true);
        }

        internal TempFolder()
        {
            FullPath = Directory.CreateTempSubdirectory(prefix: "resume-constructor-key-ring-").FullName;
        }

        internal string FullPath { get; }
    }
}
