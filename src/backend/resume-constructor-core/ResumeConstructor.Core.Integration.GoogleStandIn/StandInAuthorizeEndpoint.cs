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
/// English and is a developer page, not a screen of the product. The route redirects to one address only, the
/// registered redirect address, and reads no value that changes how the provider signs or what it claims beyond
/// the address, the verified flag and the subject. It writes that redirect on the response itself, so the
/// destination, which holds the code and the state value, reaches no log.
/// </summary>
internal static class StandInAuthorizeEndpoint
{
    /// <summary>The path of the authorize route, which is also the address the form is sent to.</summary>
    internal const string Path = GoogleStandInRegistration.BasePath + "/authorize";

    /// <summary>The name of the request parameter that holds the PKCE challenge.</summary>
    internal const string ChallengeParameter = "code_challenge";

    /// <summary>The one challenge method the stand-in takes.</summary>
    internal const string ChallengeMethod = "S256";

    /// <summary>Maps the authorize route, outside the published contract.</summary>
    /// <param name="app">The route builder to map the route on.</param>
    internal static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(pattern: Path, handler: Handle).ExcludeFromDescription();
    }

    /// <summary>
    /// Answers a request of the browser. A request the provider refuses is answered 400 with a short plain text
    /// and is never redirected: one whose client id is not the configured one, whose redirect address is not the
    /// registered one, whose response type is not <c>code</c>, or whose challenge or challenge method
    /// <c>S256</c> is missing. The action cancel redirects to the registered redirect address with
    /// <c>error=access_denied</c> and the state. The action continue keeps a code with what its token needs and
    /// redirects there with the code and the state; without an address it shows the page again with the status
    /// 400 and keeps no code. Any other request shows the page. The address is kept as it was typed, without the
    /// blanks around it. The subject is the one the form names, or else one derived from the address in upper
    /// case, so one address is always the same account.
    /// </summary>
    /// <param name="request">The request, whose query holds the parameters of the client and of the form.</param>
    /// <param name="options">The settings of the stand-in, which hold the client and the redirect address.</param>
    /// <param name="state">The state of the stand-in, which keeps the code.</param>
    /// <param name="timeProvider">The clock of the host, which gives the issue time of the code.</param>
    /// <returns>The page, the refusal, or the redirect to the registered redirect address.</returns>
    internal static IResult Handle(
            HttpRequest request,
            IOptions<GoogleStandInOptions> options,
            StandInState state,
            TimeProvider timeProvider)
    {
        IQueryCollection query = request.Query;
        GoogleStandInOptions settings = options.Value;
        string? refusal = RefusalOf(query: query, settings: settings);
        if (refusal is not null)
        {
            return TypedResults.Text(
                    content: refusal,
                    contentType: PlainContentType,
                    contentEncoding: Encoding.UTF8,
                    statusCode: StatusCodes.Status400BadRequest);
        }

        HttpResponse response = request.HttpContext.Response;
        string action = Value(query: query, name: ActionField);
        if (Same(left: action, right: Cancel))
        {
            return RedirectWith(
                    response: response,
                    settings: settings,
                    name: ErrorParameter,
                    value: AccessDenied,
                    query: query);
        }

        if (!Same(left: action, right: Continue))
        {
            return Page(query: query, statusCode: StatusCodes.Status200OK, message: null);
        }

        string email = Value(query: query, name: EmailField).Trim();
        if (email.Length == 0)
        {
            return Page(query: query, statusCode: StatusCodes.Status400BadRequest, message: AddressMissing);
        }

        string code = state.Issue(
                claims: Claims(query: query, email: email),
                challenge: Value(query: query, name: ChallengeParameter),
                redirectAddress: settings.RedirectAddress,
                issuedAt: timeProvider.GetUtcNow());
        return RedirectWith(
                response: response,
                settings: settings,
                name: CodeParameter,
                value: code,
                query: query);
    }

    private const string EmailField = "email";
    private const string VerifiedField = "verified";
    private const string SubjectField = "sub";
    private const string ActionField = "action";
    private const string Continue = "continue";
    private const string Cancel = "cancel";
    private const string True = "true";

    private const string ClientIdParameter = "client_id";
    private const string RedirectAddressParameter = "redirect_uri";
    private const string ResponseTypeParameter = "response_type";
    private const string ChallengeMethodParameter = "code_challenge_method";
    private const string StateParameter = "state";
    private const string NonceParameter = "nonce";
    private const string CodeParameter = "code";
    private const string ErrorParameter = "error";
    private const string CodeResponseType = "code";
    private const string AccessDenied = "access_denied";

    private const string SubjectClaim = "sub";
    private const string EmailClaim = "email";
    private const string EmailVerifiedClaim = "email_verified";
    private const string NonceClaim = "nonce";

    private const int DefaultSubjectLength = 21;

    private const string UnknownClient = "The client_id is not the client of the Google stand-in.";
    private const string OtherRedirectAddress = "The redirect_uri is not the registered redirect address.";
    private const string OtherResponseType = "The response_type must be code.";
    private const string ChallengeMissing = "A code_challenge with the code_challenge_method S256 is required.";
    private const string AddressMissing = "Type an e-mail address to continue.";

    private const string PlainContentType = "text/plain";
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
                    + $"<h1>{Title}</h1>\n";

    private const string FormStart = $"<form method=\"get\" action=\"{Path}\">\n";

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
    /// the form sends still holds what the client asked. No other value of a request is read or passed on.
    /// </summary>
    private static readonly string[] _requestParameters =
    [
        ClientIdParameter,
        RedirectAddressParameter,
        ResponseTypeParameter,
        "scope",
        StateParameter,
        NonceParameter,
        ChallengeParameter,
        ChallengeMethodParameter,
        "prompt",
    ];

    private static string Value(IQueryCollection query, string name)
    {
        return query[name].ToString();
    }

    private static bool Same(string left, string right)
    {
        return string.Equals(a: left, b: right, comparisonType: StringComparison.Ordinal);
    }

    private static string? RefusalOf(IQueryCollection query, GoogleStandInOptions settings)
    {
        if (!Same(left: Value(query: query, name: ClientIdParameter), right: settings.ClientId))
        {
            return UnknownClient;
        }

        if (!Same(left: Value(query: query, name: RedirectAddressParameter), right: settings.RedirectAddress))
        {
            return OtherRedirectAddress;
        }

        if (!Same(left: Value(query: query, name: ResponseTypeParameter), right: CodeResponseType))
        {
            return OtherResponseType;
        }

        bool hasChallenge = Value(query: query, name: ChallengeParameter).Length > 0
                && Same(left: Value(query: query, name: ChallengeMethodParameter), right: ChallengeMethod);
        return hasChallenge ? null : ChallengeMissing;
    }

    private static JsonObject Claims(IQueryCollection query, string email)
    {
        string subject = Value(query: query, name: SubjectField).Trim();
        var claims = new JsonObject
        {
            [SubjectClaim] = subject.Length == 0 ? DefaultSubject(email: email) : subject,
            [EmailClaim] = email,
            [EmailVerifiedClaim] = Same(left: Value(query: query, name: VerifiedField), right: True),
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

    /// <summary>
    /// Redirects the browser to the registered redirect address with one value and the state. The status 302
    /// and the header <c>Location</c> are written on the response itself, and the answer is the empty result,
    /// which writes nothing more. The redirect result of the framework is not used: it writes its destination
    /// to the log at <c>Information</c>, and this destination holds the code and the state value.
    /// </summary>
    private static EmptyHttpResult RedirectWith(
            HttpResponse response,
            GoogleStandInOptions settings,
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
        response.Redirect(location: QueryHelpers.AddQueryString(uri: settings.RedirectAddress, queryString: values));
        return TypedResults.Empty;
    }

    private static ContentHttpResult Page(IQueryCollection query, int statusCode, string? message)
    {
        var html = new StringBuilder();
        html.Append(value: PageStart);
        if (message is not null)
        {
            html.Append(value: $"<p role=\"alert\">{Encode(text: message)}</p>\n");
        }

        html.Append(value: FormStart);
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
                contentEncoding: Encoding.UTF8,
                statusCode: statusCode);
    }

    private static string Encode(string text)
    {
        return HtmlEncoder.Default.Encode(value: text);
    }
}
