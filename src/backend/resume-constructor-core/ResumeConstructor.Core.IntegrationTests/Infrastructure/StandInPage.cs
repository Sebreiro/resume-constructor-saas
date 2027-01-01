using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.WebUtilities;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// The page of the Google stand-in as a person uses it: a test gives the address the product sends the browser
/// to, and the helper sends what the form of the page sends for one of its two buttons.
/// </summary>
internal static class StandInPage
{
    /// <summary>
    /// Sends the form of the page of the stand-in and returns the address the stand-in redirects to. The request
    /// goes to the path and the query of the given address at the test client, so the parameters of the product
    /// travel with it as the hidden fields of the form do. The fields of the form are added: the e-mail address,
    /// the box of the verified flag when it is ticked, the subject, and the button that was pressed. The client
    /// must not follow a redirect by itself.
    /// </summary>
    /// <param name="client">A client of the test host that follows no redirect by itself.</param>
    /// <param name="address">The address of the page, as the product built it for the browser.</param>
    /// <param name="email">The e-mail address typed into the page.</param>
    /// <param name="verified">Whether the box that calls the address verified is ticked.</param>
    /// <param name="subject">The subject typed into the page, or nothing to let the stand-in derive one.</param>
    /// <param name="cancel">Whether the button cancel is pressed; otherwise the button continue.</param>
    /// <returns>The address of the redirect: the registered redirect address with what the stand-in answers.</returns>
    internal static async Task<Uri> SubmitAsync(
            HttpClient client,
            string address,
            string email,
            bool verified = true,
            string? subject = null,
            bool cancel = false)
    {
        var fields = new Dictionary<string, string?>(comparer: StringComparer.Ordinal)
        {
            [EmailField] = email,
            [SubjectField] = subject ?? string.Empty,
            [ActionField] = cancel ? Cancel : Continue,
        };
        if (verified)
        {
            fields[VerifiedField] = True;
        }

        string page = new Uri(uriString: address).PathAndQuery;
        using HttpResponseMessage response = await client.GetAsync(
                requestUri: QueryHelpers.AddQueryString(uri: page, queryString: fields),
                cancellationToken: TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.Redirect);
        return response.Headers.Location.ShouldNotBeNull();
    }

    private const string EmailField = "email";
    private const string VerifiedField = "verified";
    private const string SubjectField = "sub";
    private const string ActionField = "action";
    private const string Continue = "continue";
    private const string Cancel = "cancel";
    private const string True = "true";
}
