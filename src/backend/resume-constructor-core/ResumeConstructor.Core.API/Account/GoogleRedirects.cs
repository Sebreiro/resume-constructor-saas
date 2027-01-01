using System;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using ResumeConstructor.Core.API.Abstractions.Account;

namespace ResumeConstructor.Core.API.Account;

/// <summary>
/// Builds every address a sign-in with Google sends the browser to, and sends the browser there. Each address
/// is a page of the app: the public address of the settings followed by a fixed path. Nothing of a request is
/// part of an address, so neither a <c>Host</c> header nor a value of a query can send a browser elsewhere.
/// The return path the app gave at the start is given back to the app as one escaped value of the query and is
/// never read here: the app decides by its own list of paths whether it follows it.
/// </summary>
internal static class GoogleRedirects
{
    /// <summary>The path of the sign-in page of the app.</summary>
    internal const string SignInPath = "/sign-in";

    /// <summary>The path of the page of the app that finishes a sign-up with Google.</summary>
    internal const string SignUpPath = "/sign-up/google";

    /// <summary>The path of the account page of the app, where a connect of a Google account ends.</summary>
    internal const string AccountPath = "/account";

    /// <summary>The name of the value of the address of the sign-in page that holds the return path.</summary>
    internal const string ReturnToName = "returnTo";

    /// <summary>
    /// Builds the address of the sign-in page of the app: the public address, <see cref="SignInPath"/>, the
    /// return path as the value <see cref="ReturnToName"/> when there is one, and the result of the sign-in as
    /// the value <see cref="GoogleResultCodes.QueryName"/> when there is one. Both values are escaped as values
    /// of a query, so what a return path holds stays inside its one value.
    /// </summary>
    /// <param name="options">The settings that hold the public address of the app.</param>
    /// <param name="returnTo">The return path the app gave at the start, or nothing.</param>
    /// <param name="code">The result of the sign-in, one of <see cref="GoogleResultCodes"/>, or nothing.</param>
    /// <returns>The absolute address of the sign-in page.</returns>
    internal static string SignInPage(GoogleFlowOptions options, string? returnTo, string? code)
    {
        string address = PageOf(options: options, path: SignInPath);
        char separator = '?';
        if (returnTo is not null)
        {
            address += $"{separator}{ReturnToName}={Uri.EscapeDataString(stringToEscape: returnTo)}";
            separator = '&';
        }

        if (code is not null)
        {
            address += $"{separator}{GoogleResultCodes.QueryName}={Uri.EscapeDataString(stringToEscape: code)}";
        }

        return address;
    }

    /// <summary>
    /// Builds the address of the page of the app that finishes a sign-up with Google: the public address and
    /// <see cref="SignUpPath"/>, with no value.
    /// </summary>
    /// <param name="options">The settings that hold the public address of the app.</param>
    /// <returns>The absolute address of the page.</returns>
    internal static string SignUpPage(GoogleFlowOptions options)
    {
        return PageOf(options: options, path: SignUpPath);
    }

    /// <summary>
    /// Builds the address of the account page of the app for the end of a connect: the public address,
    /// <see cref="AccountPath"/> and the result of the connect as the one value
    /// <see cref="GoogleResultCodes.QueryName"/>, escaped as a value of a query. A connect keeps no return
    /// path, so the address never holds one.
    /// </summary>
    /// <param name="options">The settings that hold the public address of the app.</param>
    /// <param name="code">The result of the connect, one of <see cref="GoogleResultCodes"/>.</param>
    /// <returns>The absolute address of the account page.</returns>
    internal static string AccountPage(GoogleFlowOptions options, string code)
    {
        string address = PageOf(options: options, path: AccountPath);
        return $"{address}?{GoogleResultCodes.QueryName}={Uri.EscapeDataString(stringToEscape: code)}";
    }

    /// <summary>
    /// Sends the browser to an address: the status 302 and the header <c>Location</c> are written on the
    /// response itself, with <c>Cache-Control: no-store</c>, and the answer is the empty result, which writes
    /// nothing more, so the answer has no body. The redirect result of the framework is not used: it writes
    /// its destination to the log, and a destination holds the return path, a text a browser gave.
    /// </summary>
    /// <param name="response">The response of the request that is answered.</param>
    /// <param name="address">An address built by this class.</param>
    /// <returns>The empty result, for the handler to return.</returns>
    internal static EmptyHttpResult Send(HttpResponse response, string address)
    {
        response.Headers.CacheControl = NoStore;
        response.Redirect(location: address);
        return TypedResults.Empty;
    }

    private const string NoStore = "no-store";

    private static string PageOf(GoogleFlowOptions options, string path)
    {
        return options.PublicAddress.TrimEnd(trimChar: '/') + path;
    }
}
