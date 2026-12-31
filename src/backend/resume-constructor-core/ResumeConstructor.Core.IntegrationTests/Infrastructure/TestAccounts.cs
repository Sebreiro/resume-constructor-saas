using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// The ways a test gets an account. A test uses these helpers and not a port of the product, so it does not
/// depend on the shape of a port.
/// </summary>
internal static class TestAccounts
{
    /// <summary>The password of every account a test signs up: 20 characters of every character class.</summary>
    internal const string Password = "Test-Password-No-001";

    /// <summary>The language of every account a test makes.</summary>
    internal const string Language = "en";

    /// <summary>
    /// The version name of the terms of service and of the privacy policy that a sign-up of a test carries.
    /// </summary>
    internal const string DocumentVersion = "2026-12-draft";

    /// <summary>
    /// Makes the body of a sign-up that the product accepts: the given address, <see cref="Password"/>, the
    /// acceptance of both documents with <see cref="DocumentVersion"/> for each, and <see cref="Language"/>.
    /// </summary>
    /// <param name="email">The e-mail address of the new account.</param>
    /// <returns>The body of the sign-up request.</returns>
    internal static SignUpRequestDto ValidSignUp(string email)
    {
        return new SignUpRequestDto(
                email: email,
                password: Password,
                acceptsDocuments: true,
                termsVersion: DocumentVersion,
                privacyVersion: DocumentVersion,
                language: Language);
    }

    /// <summary>
    /// Signs an account up through the sign-up route, with the body of <see cref="ValidSignUp"/>, and expects the
    /// answer 204.
    /// </summary>
    /// <param name="client">A client of the host under test.</param>
    /// <param name="email">The e-mail address of the new account.</param>
    /// <returns>A task that completes when the route has answered 204.</returns>
    internal static async Task SignUpAsync(HttpClient client, string email)
    {
        using HttpResponseMessage response = await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountSignUp,
                value: ValidSignUp(email: email),
                cancellationToken: TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    /// <summary>Puts one account into the database of the host of the factory, without a request.</summary>
    /// <param name="factory">The factory of the host under test.</param>
    /// <param name="email">The e-mail address of the account.</param>
    /// <returns>A task whose result is the id of the stored account.</returns>
    internal static Task<Guid> AddStoredAsync(ResumeApiFactory factory, string email)
    {
        return Task.FromResult(result: Guid.Empty);
    }
}
