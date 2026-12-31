namespace ResumeConstructor.Core.DAL.Accounts;

/// <summary>
/// The form in which a token of Identity leaves the data access layer and comes back to it. This first version
/// only has the two signatures: it passes a token on unchanged and decodes nothing.
/// </summary>
internal static class LinkToken
{
    /// <summary>Gives the form of a token that leaves the data access layer.</summary>
    /// <param name="token">The token as Identity made it.</param>
    /// <returns>The token, unchanged.</returns>
    internal static string Encode(string token)
    {
        return token;
    }

    /// <summary>Reads a text that came back to the data access layer as a token.</summary>
    /// <param name="text">The text to read.</param>
    /// <param name="token">The text, unchanged.</param>
    /// <returns>Always false: no text decodes yet.</returns>
    internal static bool TryDecode(string text, out string token)
    {
        token = text;
        return false;
    }
}
