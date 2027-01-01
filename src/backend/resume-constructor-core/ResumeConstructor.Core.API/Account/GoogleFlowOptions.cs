using System;

namespace ResumeConstructor.Core.API.Account;

/// <summary>
/// The settings of the HTTP layer for a sign-in with Google, bound from two sections of the settings: the
/// lifetimes of the two cookies from the section <c>Google</c>, and the public address of the app from the
/// section <c>App</c>. The setters are private; the binder writes them. The other values of the section
/// <c>Google</c> belong to the client of the identity provider, and this class reads none of them.
/// </summary>
internal sealed class GoogleFlowOptions
{
    /// <summary>
    /// Gets how long a sign-in at Google may take, from the setting <c>Google:FlowLifetime</c>: the flow
    /// cookie that is set at the start is too old for the callback after this time.
    /// </summary>
    public TimeSpan FlowLifetime { get; private set; }

    /// <summary>
    /// Gets how long a sign-up with Google waits for the acceptance of the documents, from the setting
    /// <c>Google:SignUpLifetime</c>: the cookie of the pending sign-up is too old after this time.
    /// </summary>
    public TimeSpan SignUpLifetime { get; private set; }

    /// <summary>
    /// Gets the public address of the app, from the setting <c>App:PublicAddress</c>: an absolute address with
    /// no path, with or without a slash at its end. Every address the HTTP layer builds for a sign-in with
    /// Google starts with it, and none is built from a request. The application layer checks the setting when
    /// the host starts, so a host without it does not start.
    /// </summary>
    public string PublicAddress { get; private set; } = string.Empty;

    /// <summary>The name of the section of the settings that holds the two lifetimes.</summary>
    internal const string SectionName = "Google";

    /// <summary>The name of the section of the settings that holds the public address of the app.</summary>
    internal const string AppSectionName = "App";
}
