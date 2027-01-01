using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.API.Account;

namespace ResumeConstructor.Core.API.Protection;

/// <summary>
/// The limit of the callback of a Google sign-in, the route the identity provider sends the browser back to, per
/// client address, counted in a fixed window with the numbers of the setting <c>RateLimits:GoogleCallback</c>.
/// The caller of the callback is a browser that comes from another site and shows whatever the answer is, so a
/// callback over the limit is not answered with the status 429 and a problem body: the browser is sent to the
/// sign-in page of the app with the result <see cref="GoogleResultCodes.Failed"/>, as after every other refusal
/// of the callback, and the answer deletes the flow cookie, which ends the sign-in the callback carried.
/// </summary>
internal sealed class GoogleCallbackLimitPolicy : ClientAddressLimitPolicy
{
    /// <summary>Initializes a new instance of the <see cref="GoogleCallbackLimitPolicy"/> class.</summary>
    /// <param name="options">The numbers of the limits.</param>
    /// <param name="flowOptions">The settings that hold the public address of the app.</param>
    /// <param name="cookies">The helper that deletes the flow cookie.</param>
    public GoogleCallbackLimitPolicy(
            IOptions<RateLimitOptions> options,
            IOptions<GoogleFlowOptions> flowOptions,
            GoogleCookies cookies)
            : base(entry: options.Value.GoogleCallback)
    {
        _flowOptions = flowOptions;
        _cookies = cookies;
    }

    /// <summary>The name under which a route takes the limit.</summary>
    internal const string Name = "google-callback";

    /// <summary>
    /// Answers a callback over the limit with a redirect to the sign-in page of the app with the result
    /// <see cref="GoogleResultCodes.Failed"/>, and deletes the flow cookie. Nothing of the request is read: not
    /// its values and not its flow cookie, so the address holds no return path. The answer has no body and no
    /// <c>Retry-After</c>.
    /// </summary>
    /// <param name="context">The refused request and the lease that refused it.</param>
    /// <param name="cancellationToken">The token of the request.</param>
    /// <returns>A task that is complete: the redirect is written on the response.</returns>
    protected override ValueTask Reject(OnRejectedContext context, CancellationToken cancellationToken)
    {
        HttpContext httpContext = context.HttpContext;
        _cookies.DeleteFlow(httpContext: httpContext);
        _ = GoogleRedirects.Send(
                response: httpContext.Response,
                address: GoogleRedirects.SignInPage(
                        options: _flowOptions.Value,
                        returnTo: null,
                        code: GoogleResultCodes.Failed));
        return ValueTask.CompletedTask;
    }

    private readonly IOptions<GoogleFlowOptions> _flowOptions;
    private readonly GoogleCookies _cookies;
}
