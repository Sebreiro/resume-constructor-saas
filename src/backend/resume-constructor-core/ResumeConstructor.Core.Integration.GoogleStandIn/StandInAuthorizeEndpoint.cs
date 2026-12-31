using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.Integration.GoogleStandIn;

/// <summary>
/// The authorize route of the stand-in, the page a developer sees in place of Google's account chooser. It is a
/// plain HTML form sent with <c>GET</c>, with no script and no style sheet: the e-mail address to sign in as, a
/// box that says whether the provider calls the address verified, an optional subject, and the two actions
/// continue and cancel. The parameters of the request travel through the form as hidden fields. The page is in
/// English and is a developer page, not a screen of the product.
/// </summary>
internal static class StandInAuthorizeEndpoint
{
    /// <summary>The path of the authorize route, which is also the address the form is sent to.</summary>
    internal const string Path = GoogleStandInRegistration.BasePath + "/authorize";

    /// <summary>Maps the authorize route, outside the published contract.</summary>
    /// <param name="app">The route builder to map the route on.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(pattern: Path, handler: Handle).ExcludeFromDescription();
    }

    /// <summary>
    /// Shows the form, or, for the action continue, keeps a code with what its token needs and redirects to the
    /// registered redirect address with the code and the state of the request. The address is kept as it was
    /// typed, without the blanks around it. The subject is the one the form names, or else one derived from the
    /// address, so one address is always the same account.
    /// </summary>
    /// <param name="request">The request, whose query holds the parameters of the client and of the form.</param>
    /// <param name="options">The settings of the stand-in, which hold the registered redirect address.</param>
    /// <param name="state">The state of the stand-in, which keeps the code.</param>
    /// <param name="timeProvider">The clock of the host, which gives the issue time of the code.</param>
    /// <returns>The page, or the redirect to the registered redirect address.</returns>
    internal static IResult Handle(
            HttpRequest request,
            IOptions<GoogleStandInOptions> options,
            StandInState state,
            TimeProvider timeProvider)
    {
        IQueryCollection query = request.Query;
        if (!string.Equals(a: Value(query: query, name: ActionField), b: Continue, comparisonType: Ordinal))
        {
            return Page(query: query);
        }

        string redirectAddress = options.Value.RedirectAddress;
        string code = state.Issue(
                claims: Claims(query: query),
                challenge: Value(query: query, name: ChallengeParameter),
                redirectAddress: redirectAddress,
                issuedAt: timeProvider.GetUtcNow());
        return RedirectWith(redirectAddress: redirectAddress, name: CodeParameter, value: code, query: query);
    }

    private const StringComparison Ordinal = StringComparison.Ordinal;

    private const string EmailField = "email";
    private const string VerifiedField = "verified";
    private const string SubjectField = "sub";
    private const string ActionField = "action";
    private const string Continue = "continue";
    private const string Cancel = "cancel";
    private const string True = "true";

    private const string StateParameter = "state";
    private const string NonceParameter = "nonce";
    private const string ChallengeParameter = "code_challenge";
    private const string CodeParameter = "code";

    private const string SubjectClaim = "sub";
    private const string EmailClaim = "email";
    private const string EmailVerifiedClaim = "email_verified";
    private const string NonceClaim = "nonce";

    private const int DefaultSubjectLength = 21;

    private const string HtmlContentType = "text/html";
    private const string Title = "Google stand-in (development only)";

    private const string PageStart =
            "<!DOCTYPE html>\n"
                    + "<html lang=\"en\">\n"
                    + "<head>\n"
                    + "<meta charset=\"utf-8\">\n"
                    + $"<title>{Title}</title>\n"
                    + "</head>\n"
                    + "<body>\n"
                    + $"<h1>{Title}</h1>\n"
                    + $"<form method=\"get\" action=\"{Path}\">\n";

    private const string PageEnd =
            $"<p><label for=\"{EmailField}\">E-mail address</label>\n"
                    + $"<input type=\"email\" id=\"{EmailField}\" name=\"{EmailField}\" autofocus></p>\n"
                    + $"<p><input type=\"checkbox\" id=\"{VerifiedField}\" name=\"{VerifiedField}\""
                    + $" value=\"{True}\" checked>\n"
                    + $"<label for=\"{VerifiedField}\">The provider says this address is verified</label></p>\n"
                    + $"<p><label for=\"{SubjectField}\">Subject (optional)</label>\n"
                    + $"<input type=\"text\" id=\"{SubjectField}\" name=\"{SubjectField}\"></p>\n"
                    + $"<p><button type=\"submit\" name=\"{ActionField}\" value=\"{Continue}\">Continue</button>\n"
                    + $"<button type=\"submit\" name=\"{ActionField}\" value=\"{Cancel}\" formnovalidate>"
                    + "Cancel</button></p>\n"
                    + "</form>\n"
                    + "</body>\n"
                    + "</html>\n";

    /// <summary>
    /// The parameters of an authorization request that travel through the form as hidden fields, so the request
    /// the form sends still holds what the client asked.
    /// </summary>
    private static readonly string[] _requestParameters =
    [
        "client_id",
        "redirect_uri",
        "response_type",
        "scope",
        StateParameter,
        NonceParameter,
        ChallengeParameter,
        "code_challenge_method",
        "prompt",
    ];

    private static string Value(IQueryCollection query, string name)
    {
        return query[name].ToString();
    }

    private static JsonObject Claims(IQueryCollection query)
    {
        string email = Value(query: query, name: EmailField).Trim();
        string subject = Value(query: query, name: SubjectField).Trim();
        var claims = new JsonObject
        {
            [SubjectClaim] = subject.Length == 0 ? DefaultSubject(email: email) : subject,
            [EmailClaim] = email,
            [EmailVerifiedClaim] = string.Equals(
                    a: Value(query: query, name: VerifiedField),
                    b: True,
                    comparisonType: Ordinal),
        };
        string nonce = Value(query: query, name: NonceParameter);
        if (nonce.Length > 0)
        {
            claims[NonceClaim] = nonce;
        }

        return claims;
    }

    private static string DefaultSubject(string email)
    {
        byte[] hash = SHA256.HashData(source: Encoding.UTF8.GetBytes(s: email.ToUpperInvariant()));
        return Convert.ToHexStringLower(inArray: hash)[..DefaultSubjectLength];
    }

    private static RedirectHttpResult RedirectWith(
            string redirectAddress,
            string name,
            string value,
            IQueryCollection query)
    {
        string state = Value(query: query, name: StateParameter);
        KeyValuePair<string, string?>[] values =
        [
            new(key: name, value: value),
            new(key: StateParameter, value: state.Length == 0 ? null : state),
        ];
        return TypedResults.Redirect(url: QueryHelpers.AddQueryString(uri: redirectAddress, queryString: values));
    }

    private static ContentHttpResult Page(IQueryCollection query)
    {
        var html = new StringBuilder();
        html.Append(value: PageStart);
        foreach (string name in _requestParameters)
        {
            string value = Value(query: query, name: name);
            if (value.Length > 0)
            {
                html.Append(value: $"<input type=\"hidden\" name=\"{name}\" value=\"{Encode(text: value)}\">\n");
            }
        }

        html.Append(value: PageEnd);
        return TypedResults.Text(
                content: html.ToString(),
                contentType: HtmlContentType,
                contentEncoding: Encoding.UTF8);
    }

    private static string Encode(string text)
    {
        return HtmlEncoder.Default.Encode(value: text);
    }
}
