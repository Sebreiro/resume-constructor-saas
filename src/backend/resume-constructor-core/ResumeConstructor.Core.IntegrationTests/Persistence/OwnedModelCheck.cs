using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Metadata;

namespace ResumeConstructor.Core.IntegrationTests.Persistence;

/// <summary>
/// The check that walks the model of a context and finds every table of user data that is not kept apart by account.
/// </summary>
internal static class OwnedModelCheck
{
    /// <summary>
    /// Gets the tables that belong to no single signed-in user, each with its reason. A table of user data never
    /// joins them.
    /// </summary>
    internal static IReadOnlyDictionary<string, string> Exceptions { get; } = new Dictionary<string, string>(
            comparer: StringComparer.Ordinal)
    {
        ["account"] = "It is the owner itself, and a sign-in reads it before a user is known.",
        ["account_consent"] = "It proves what a person accepted at the sign-up, when nobody is signed in yet.",
        ["account_mail_stamp"] = "It limits the e-mails to an address, also for a person who is not signed in.",
        ["account_login"] = "A sign-in with an identity provider finds the account by it, before a user is known.",
        ["outbox_message"] = "The mail worker takes the due rows of every account, and they hold no user data.",
        ["data_protection_key"] = "The keys protect the cookies and links of the whole host and belong to nobody.",
    };

    /// <summary>Finds nothing yet.</summary>
    /// <param name="model">The model of a context.</param>
    /// <returns>One line per finding, which starts with the name of the table.</returns>
    internal static IReadOnlyList<string> Find(IModel model)
    {
        return [];
    }
}
