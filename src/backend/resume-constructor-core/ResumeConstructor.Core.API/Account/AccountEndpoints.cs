using Microsoft.AspNetCore.Routing;

namespace ResumeConstructor.Core.API.Account;

/// <summary>Maps the routes of the account, which sit under <c>/api/account/</c>.</summary>
internal static class AccountEndpoints
{
    /// <summary>
    /// The tag of every account operation in the published contract. A client generator names its files after
    /// it, so the account routes share one tag.
    /// </summary>
    internal const string Tag = "account";

    /// <summary>
    /// Maps the routes of the account: the sign-up route, the route that verifies an address, the route that
    /// sends the verification e-mail again, the sign-in route, the session route, the sign-out route, the route
    /// that sends the e-mail with a reset link, the route that sets a new password with the link, the
    /// language route, the route that starts a sign-in with Google, the callback the identity provider sends
    /// the browser back to, the route that tells whose sign-up with Google is pending, the route that
    /// finishes a sign-up with Google, the route that tells which ways to sign in the account has, the
    /// route that gives the account a password, the route that removes the password of the account and the
    /// route that disconnects the Google account of the account.
    /// </summary>
    /// <param name="app">The route builder to map the routes on.</param>
    /// <returns>The same route builder, so that calls can be chained.</returns>
    internal static IEndpointRouteBuilder MapAccount(this IEndpointRouteBuilder app)
    {
        SignUpEndpoint.Map(app: app);
        VerifyEmailEndpoint.Map(app: app);
        ResendVerificationEndpoint.Map(app: app);
        SignInEndpoint.Map(app: app);
        SessionEndpoint.Map(app: app);
        SignOutEndpoint.Map(app: app);
        ForgotPasswordEndpoint.Map(app: app);
        ResetPasswordEndpoint.Map(app: app);
        LanguageEndpoint.Map(app: app);
        GoogleStartEndpoint.Map(app: app);
        GoogleCallbackEndpoint.Map(app: app);
        GooglePendingSignUpEndpoint.Map(app: app);
        GoogleSignUpEndpoint.Map(app: app);
        SignInMethodsEndpoint.Map(app: app);
        SetPasswordEndpoint.Map(app: app);
        RemovePasswordEndpoint.Map(app: app);
        GoogleUnlinkEndpoint.Map(app: app);
        return app;
    }
}
