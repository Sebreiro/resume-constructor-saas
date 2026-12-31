using System;
using System.Buffers;
using System.Buffers.Text;
using System.Text;
using System.Text.Unicode;

namespace ResumeConstructor.Core.DAL.Accounts;

/// <summary>
/// The form in which a token of Identity leaves the data access layer and comes back to it: the UTF-8 bytes of
/// the token in URL-safe Base64 without padding. Identity's own token holds characters that an address does not
/// carry safely; this form holds only letters, digits, hyphens and underscores, so it stands in the fragment of
/// a link as it is. No layer above the data access layer knows the raw form. The class keeps nothing and writes
/// nothing: a token is never stored and never logged.
/// </summary>
internal static class LinkToken
{
    /// <summary>Gives the URL-safe form of a token of Identity.</summary>
    /// <param name="token">The token as Identity made it.</param>
    /// <returns>The token as a text of letters, digits, hyphens and underscores.</returns>
    internal static string Encode(string token)
    {
        return Base64Url.EncodeToString(source: Encoding.UTF8.GetBytes(s: token));
    }

    /// <summary>
    /// Reads the URL-safe form of a token back into the token of Identity. A text decodes when it has the form
    /// <see cref="Encode"/> gives: it is not empty, holds no character outside the alphabet, so no padding and no
    /// blank, has a length an encoding can have, and its bytes are UTF-8 text. Any other text is an answer, not
    /// an error: the text comes with a request, and nothing here throws for it. Whether the token is one that
    /// Identity made, and for whom, is for Identity to say.
    /// </summary>
    /// <param name="text">The text to read, as it came with a request.</param>
    /// <param name="token">The token of Identity when the text decodes; otherwise an empty text.</param>
    /// <returns>True when the text decodes, false when it is not the URL-safe form of a text.</returns>
    internal static bool TryDecode(string text, out string token)
    {
        token = string.Empty;
        if (text.Length == 0 || text.AsSpan().ContainsAnyExcept(values: _alphabet))
        {
            return false;
        }

        byte[] buffer = new byte[Base64Url.GetMaxDecodedLength(base64Length: text.Length)];
        OperationStatus status = Base64Url.DecodeFromChars(
                source: text,
                destination: buffer,
                charsConsumed: out _,
                bytesWritten: out int written);
        if (status != OperationStatus.Done)
        {
            return false;
        }

        ReadOnlySpan<byte> bytes = buffer.AsSpan(start: 0, length: written);
        if (!Utf8.IsValid(value: bytes))
        {
            return false;
        }

        token = Encoding.UTF8.GetString(bytes: bytes);
        return true;
    }

    private static readonly SearchValues<char> _alphabet = SearchValues.Create(
            values: "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_");
}
