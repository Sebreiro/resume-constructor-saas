using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ResumeConstructor.Core.ArchitectureTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.ArchitectureTests.Sources;

/// <summary>
/// Proof of the list of bulk writes. An exemption from the ban covers its whole method, so a lifted query filter or a
/// write on a table with user data would compile inside it. The methods that have one are therefore named here, and a
/// new one is a decision that a reviewer sees.
/// </summary>
public sealed partial class BulkWriteExemptionTests
{
    /// <summary>
    /// The methods of the DAL project with an exemption from the banned APIs are the eight bulk writes of the e-mail
    /// queue and of the account stores, and no other. The check reads the source text: an exemption that is not
    /// followed by a method declaration it can read, such as one on a class or on an assembly, is reported too.
    /// </summary>
    [Fact]
    public void BannedApiExemptions_InTheDalProject_AreTheEightBulkWrites()
    {
        string folder = Path.Combine(path1: RepositoryFiles.SolutionDirectory, path2: "ResumeConstructor.Core.DAL");

        RepositoryFiles.Find(directory: folder, pattern: "*.cs")
                .SelectMany(selector: ExemptedMethods)
                .ShouldBe(expected: _bulkWrites, ignoreOrder: true);
    }

    private const string DeclarationPattern =
            "\\G[^\"]*\",\\s*Justification = \"[^\"]+\"\\)\\]\\s*"
                    + "((public|internal|private|protected|static|async|override|virtual|sealed)\\s+)+"
                    + "\\S+\\s+(?<name>[A-Za-z_][A-Za-z0-9_]*)\\s*(<[^>(]*>)?\\s*\\(";

    private static readonly string[] _bulkWrites =
    [
        "AccountMailQueue.cs: TakeStampAsync",
        "AccountRestartStore.cs: ReplaceConsentsAsync",
        "AccountRestartStore.cs: TakeMailStampAsync",
        "OutboxStore.cs: TryTakeAsync",
        "OutboxStore.cs: ReleaseExpiredAsync",
        "OutboxStore.cs: DeleteAsync",
        "OutboxStore.cs: RescheduleAsync",
        "OutboxStore.cs: ParkAsync",
    ];

    private static IEnumerable<string> ExemptedMethods(string file)
    {
        string text = File.ReadAllText(path: file);
        foreach (Match rule in BannedApiRule().Matches(input: text))
        {
            Match declaration = ExemptedDeclaration().Match(input: text, startat: rule.Index + rule.Length);
            int line = text[..rule.Index].Count(predicate: character => character == '\n') + 1;
            string method = declaration.Success
                    ? declaration.Groups[groupname: "name"].Value
                    : $"line {line}: no readable method declaration after the exemption";
            yield return $"{Path.GetFileName(path: file)}: {method}";
        }
    }

    [GeneratedRegex("RS0030", RegexOptions.ExplicitCapture, 5000)]
    private static partial Regex BannedApiRule();

    [GeneratedRegex(DeclarationPattern, RegexOptions.ExplicitCapture, 5000)]
    private static partial Regex ExemptedDeclaration();
}
