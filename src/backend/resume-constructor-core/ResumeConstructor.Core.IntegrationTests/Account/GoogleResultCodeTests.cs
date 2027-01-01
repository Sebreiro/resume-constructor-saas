using System;
using System.Linq;
using System.Reflection;
using ResumeConstructor.Core.API.Abstractions;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Account;

/// <summary>
/// Proofs of the names the Google callback adds to the address it redirects to. The web app holds the same
/// names in one place of its own, so the list is pinned here: a new, a renamed or a removed name fails a test,
/// and both sides change together. The constants of <c>GoogleResultCodes</c> are read by reflection, so a
/// constant that no test names is seen too.
/// </summary>
public sealed class GoogleResultCodeTests
{
    /// <summary>
    /// The public constants of the class other than the name of the query value are exactly the six result
    /// codes: cancelled, failed, the address is not verified, an account exists, the Google account is in use,
    /// and connected.
    /// </summary>
    [Fact]
    public void GoogleResultCodes_AllValues_AreTheSixPinnedNames()
    {
        string?[] values =
        [
            .. Constants()
                    .Where(predicate: constant => !IsQueryName(constant: constant))
                    .Select(selector: constant => constant.GetRawConstantValue() as string),
        ];

        values.ShouldBe(expected: _resultCodes, ignoreOrder: true);
    }

    /// <summary>The query value that carries a result code is named <c>google</c>.</summary>
    [Fact]
    public void GoogleResultCodes_QueryName_IsGoogle()
    {
        FieldInfo? queryName = Constants().SingleOrDefault(predicate: IsQueryName);

        queryName.ShouldNotBeNull(customMessage: $"{ContractTypeName} has no constant {QueryNameMember}.");
        queryName.GetRawConstantValue().ShouldBe(expected: "google");
    }

    private const string ContractTypeName = "ResumeConstructor.Core.API.Abstractions.Account.GoogleResultCodes";
    private const string QueryNameMember = "QueryName";

    private static readonly string[] _resultCodes =
    [
        "cancelled",
        "failed",
        "email-not-verified",
        "account-exists",
        "google-in-use",
        "connected",
    ];

    private static FieldInfo[] Constants()
    {
        Type? contractType = typeof(ApiRoutes).Assembly.GetType(name: ContractTypeName);

        contractType.ShouldNotBeNull(customMessage: $"The HTTP contract has no type {ContractTypeName}.");
        return
        [
            .. contractType
                    .GetFields(bindingAttr: BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                    .Where(predicate: field => field.IsLiteral),
        ];
    }

    private static bool IsQueryName(FieldInfo constant)
    {
        return string.Equals(a: constant.Name, b: QueryNameMember, comparisonType: StringComparison.Ordinal);
    }
}
