using System.Collections.Generic;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.Application.Account;

/// <summary>
/// Checks <see cref="DocumentOptions"/> when the host starts: each of the two version names holds a text, so a
/// missing setting stops the start too. A failure names the full setting, such as
/// <c>Documents:TermsVersion</c>.
/// </summary>
internal sealed class DocumentOptionsValidator : IValidateOptions<DocumentOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, DocumentOptions options)
    {
        List<string> failures = [];
        AddIfBlank(failures: failures, value: options.TermsVersion, setting: nameof(DocumentOptions.TermsVersion));
        AddIfBlank(
                failures: failures,
                value: options.PrivacyVersion,
                setting: nameof(DocumentOptions.PrivacyVersion));
        return failures.Count == 0
                ? ValidateOptionsResult.Success
                : ValidateOptionsResult.Fail(failures: failures);
    }

    private static void AddIfBlank(List<string> failures, string value, string setting)
    {
        if (string.IsNullOrWhiteSpace(value: value))
        {
            failures.Add(item: $"The setting {DocumentOptions.SectionName}:{setting} is missing or empty.");
        }
    }
}
